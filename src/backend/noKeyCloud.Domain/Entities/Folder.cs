namespace noKeyCloud.Domain.Entities;

public class Folder
{
    
    public Guid Id { get; private set; }
    
    public byte[] EncryptedName { get; private set; }
    
    public byte[] EncryptedKey { get; private set; }
    
    public DateTime CreatedAt { get; private set; }
    
    public DateTime UpdatedAt { get; private set; }
    
    
    public Guid? ParentFolderId { get; private set; }
    
    public Guid UserId { get; private set; }

    public Guid? PreviousFolderId { get; private set; }

    public DateTime? TrashedAt { get; private set; } = null;

    public bool IsTrash { get; private set; }

    public bool IsInTrash => PreviousFolderId != null;
    
    
    //Navigation
    
    public User User { get; private set; }
    
    public Folder ParentFolder { get; private set; }
    
    private readonly List<Folder> _subFolders = new();
    public IReadOnlyCollection<Folder> SubFolders => _subFolders.AsReadOnly();
    
    private readonly List<File> _files = new();
    public IReadOnlyCollection<File> Files => _files.AsReadOnly();
    
    //Validation

    public Folder(Guid id, byte[] encryptedName, byte[] encryptedKey, DateTime createdAt, DateTime updatedAt,
        Guid? parentFolderId, Guid userId, bool isTrash = false)
    {
        Id = id;
        EncryptedName = encryptedName;
        EncryptedKey = encryptedKey;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
        ParentFolderId = parentFolderId;
        UserId = userId;
        IsTrash = isTrash;
    }
    
    public void MoveToTrash(Guid trashFolderId)
    {
        if (IsTrash)
            throw new InvalidOperationException("The trash folder cannot be moved to the trash.");

        if (ParentFolderId == null)
            throw new InvalidOperationException("The root folder cannot be moved to the trash.");

        if (IsInTrash) return;

        PreviousFolderId = ParentFolderId;
        ParentFolderId = trashFolderId;
        TrashedAt = DateTime.UtcNow;
        UpdatedAt = TrashedAt.Value;
    }

    public void Restore(Guid targetFolderId)
    {
        if (IsTrash)
            throw new InvalidOperationException("The trash folder cannot be restored.");

        ParentFolderId = targetFolderId;
        PreviousFolderId = null;
        TrashedAt = null;
        UpdatedAt = DateTime.UtcNow;
    }
    
    //EF
    private Folder()
    {
    }
}