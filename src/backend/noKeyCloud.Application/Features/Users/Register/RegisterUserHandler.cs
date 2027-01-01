using System.Text;
using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Domain.Entities;
using noKeyCloud.Application.Features.Folders;
using noKeyCloud.Domain.Enums;
using noKeyCloud.Shared.Common;
using noKeyCloud.Domain.ValueObjects;

namespace noKeyCloud.Application.Features.Users.Register;

public class RegisterUserHandler(
    IUserRepository userRepository, 
    IFolderRepository folderRepository, 
    IRegisterInviteRepository registerInviteRepository, 
    IRecoveryMethodRepository recoveryMethodRepository, 
    IOpaqueCredentialRepository opaqueCredentialRepository, 
    IMasterKeyWrapRepository masterKeyWrapRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RegisterUserCommand, Result>
{
    public async Task<Result> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var isFirstUser = !await userRepository.HasAnyUsersAsync(cancellationToken);
        RegisterInvite? validInvite = null;
        
        
        if (!isFirstUser)
        {
            if (string.IsNullOrWhiteSpace(request.RegisterInviteCode))
                return Result.Failure("An invite code is required to register.");
            
            validInvite = await registerInviteRepository.GetByCodeAsync(request.RegisterInviteCode, cancellationToken);
            
            if (validInvite == null || !validInvite.IsValid())
                return Result.Failure("Invalid, expired, or already used invite code.");
        }
        
        var normalizedUsername = request.Username.Trim().ToLowerInvariant();
        var normalizedEmail = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        
        var userExists = await userRepository.UserExistsAsync(normalizedUsername, normalizedEmail, cancellationToken);
        if (userExists)
        {
            return Result.Failure("User with the same username or email already exists.");
        }
        
        try
        {
            Argon2idParams.ValidateSalt(request.KeySalt, nameof(request.KeySalt));
            Argon2idParams.ValidateSalt(request.RecoverySalt, nameof(request.RecoverySalt));

            var recoveryArgon2idParams = new Argon2idParams(
                request.RecoveryArgon2idParams.MemorySizeKiB,
                request.RecoveryArgon2idParams.Iterations,
                request.RecoveryArgon2idParams.Parallelism);

            var argon2idParams = new Argon2idParams(
                request.Argon2idParams.MemorySizeKiB,
                request.Argon2idParams.Iterations,
                request.Argon2idParams.Parallelism);

            var userId = Guid.NewGuid();
            
            var user = new User(
                userId,
                request.UserIdentifier,
                normalizedEmail, 
                normalizedUsername, 
                isAdmin: isFirstUser);

            var temporaryNameBytes = Array.Empty<byte>();
            
            var now = DateTime.UtcNow;
            
            var rootFolderId = FolderIdHelper.GenerateRootFolderId(user.Id);
            var trashFolderId = FolderIdHelper.GenerateTrashFolderId(user.Id);

            var rootFolder = new Folder(
              id: rootFolderId,
              encryptedName: temporaryNameBytes,
              encryptedKey: request.RootFolderKey,
              createdAt: now,
              updatedAt: now,
              parentFolderId: null,
              previousParentFolderId: null,
              userId: user.Id
            );

            var trashFolder = new Folder(
              id: trashFolderId,
              encryptedName: temporaryNameBytes,
              encryptedKey: request.TrashFolderKey,
              createdAt: now,
              updatedAt: now,
              parentFolderId: null,
              previousParentFolderId: null,
              userId: user.Id
            );

            var recoveryMethod = new RecoveryMethod(
                Guid.NewGuid(),
                RecoveryMethodType.Secret_Recovery,
                request.RecoveryEncryptedMasterKey,
                request.RecoverySalt,
                recoveryArgon2idParams,
                userId);

            var registrationRecord = new OpaqueCredential(
                Guid.NewGuid(),
                userId,
                request.RegistrationRecord);

            var masterKeyWrap = new MasterKeyWrap(
                Guid.NewGuid(),
                userId,
                MasterKeyWrapType.OpaquePassword,
                request.EncryptedMasterKey,
                request.KeySalt,
                argon2idParams);

            userRepository.CreateUser(user);
            folderRepository.Add(rootFolder);
            folderRepository.Add(trashFolder);
            recoveryMethodRepository.Add(recoveryMethod);
            opaqueCredentialRepository.Add(registrationRecord);
            masterKeyWrapRepository.Add(masterKeyWrap);

            if (validInvite != null)
            {
                validInvite.MarkAsUsed();
                registerInviteRepository.Update(validInvite);
            }
            
            await unitOfWork.SaveChangesAsync(cancellationToken);

        }
        catch (Exception)
        {
            return Result.Failure("Registration failed.");
        }

        return Result.Success();
    }
}