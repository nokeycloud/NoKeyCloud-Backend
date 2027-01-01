using noKeyCloud.Domain.Entities;
using noKeyCloud.Domain.Enums;

namespace noKeyCloud.Application.Abstractions.Repositories;

public interface IMasterKeyWrapRepository
{
    void Add(MasterKeyWrap masterKeyWrap);
    void Delete(MasterKeyWrap masterKeyWrap);
    Task<MasterKeyWrap?> GetByUserIdAndTypeAsync(Guid userId, MasterKeyWrapType masterKeyWrapType,CancellationToken cancellationToken = default);
    void Update(MasterKeyWrap masterKeyWrap);
    Task<IReadOnlyList<MasterKeyWrap>> GetAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<MasterKeyWrap?> GetByIdAndUserIdAsync(Guid masterKeyWrapId, Guid userId, CancellationToken cancellationToken = default);
}