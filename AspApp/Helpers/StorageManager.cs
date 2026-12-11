namespace AspApp.Helpers;

public class StorageManager
{
    string _storagePath;
    string _rootPath;

    public StorageManager(IWebHostEnvironment env)
    {
        _rootPath = env.ContentRootPath;

        _storagePath = Path.Combine(_rootPath, "Storage");
        Directory.CreateDirectory(_storagePath);
    }


    // ********** UserAccount **********
    public DirectoryInfo UserDirectory(Guid userId)
    {
        string userPath = Path.Combine(_storagePath, userId.ToString("D"));
        return Directory.CreateDirectory(userPath);
    }
    public string UserAvatarPath(Guid userId)
    {
        string UserAvatarFullPath = Path.Combine(UserDirectory(userId).FullName, "avatar");
        //return Path.GetRelativePath(_rootPath, UserAvatarFullPath);
        return UserAvatarFullPath;
    }
    public async Task<SaveFile_ResultModel> SaveUserAvatar(Guid userId, IFormFile imageFile)
    {
        string avatarPath = UserAvatarPath(userId);
        using (FileStream fs = File.Create(avatarPath))
        {
            await imageFile.CopyToAsync(fs);
        }
        return new SaveFile_ResultModel()
        {
            SizeKB = Math.Ceiling(imageFile.Length / 1024m),
            ValidName = "avatar"
        };
    }
    public void DeleteUserAvatar(Guid userId)
    {
        string avatarPath = UserAvatarPath(userId);
        if (File.Exists(avatarPath))
        {
            File.Delete(avatarPath);
        }
    }


    // ********** Library **********
    public DirectoryInfo LibraryDirectory(Guid userId, Guid libId)
    {
        string LibraryPath =
        Path.Combine(_storagePath, userId.ToString("D"), "Libraries", libId.ToString("D"));
        return Directory.CreateDirectory(LibraryPath);
    }
    public string LibraryImagePath(Guid userId, Guid libId)
    {
        string LibraryImageFullPath = Path.Combine(LibraryDirectory(userId, libId).FullName, "image");
        //return Path.GetRelativePath(_rootPath, LibraryImageFullPath);
        return LibraryImageFullPath;
    }
    public async Task<SaveFile_ResultModel> SaveLibraryImage(Guid userId, Guid libId, IFormFile imageFile)
    {
        string imagePath = LibraryImagePath(userId, libId);
        using (FileStream fs = File.Create(imagePath))
        {
            await imageFile.CopyToAsync(fs);
        }
        return new SaveFile_ResultModel()
        {
            SizeKB = Math.Ceiling(imageFile.Length / 1024m),
            ValidName = "image"
        };
    }
    public void DeleteLibraryImage(Guid userId, Guid libId)
    {
        string imagePath = LibraryImagePath(userId, libId);
        if (File.Exists(imagePath))
        {
            File.Delete(imagePath);
        }
    }


    // ********** Shelf **********
    public DirectoryInfo ShelfDirectory(Guid userId, Guid shelfId)
    {
        string ShelfPath =
        Path.Combine(_storagePath, userId.ToString("D"), "Shelves", shelfId.ToString("D"));
        return Directory.CreateDirectory(ShelfPath);
    }
    public string ShelfImagePath(Guid userId, Guid shelfId)
    {
        string ShelfImageFullPath = Path.Combine(ShelfDirectory(userId, shelfId).FullName, "image");
        //return Path.GetRelativePath(_rootPath, ShelfImageFullPath);
        return ShelfImageFullPath;
    }
    public async Task<SaveFile_ResultModel> SaveShelfImage(Guid userId, Guid shelfId, IFormFile imageFile)
    {
        string imagePath = ShelfImagePath(userId, shelfId);
        using (FileStream fs = System.IO.File.Create(imagePath))
        {
            await imageFile.CopyToAsync(fs);
        }
        return new SaveFile_ResultModel()
        {
            SizeKB = Math.Ceiling(imageFile.Length / 1024m),
            ValidName = "image"
        };
    }
    public void DeleteShelfImage(Guid userId, Guid shelfId)
    {
        string imagePath = ShelfImagePath(userId, shelfId);
        if (File.Exists(imagePath))
        {
            File.Delete(imagePath);
        }
    }


    // ********** Document **********
    public DirectoryInfo DocumentDirectory(Guid userId, Guid docId)
    {
        string DocumentPath =
        Path.Combine(_storagePath, userId.ToString("D"), "Documents", docId.ToString("D"));
        return Directory.CreateDirectory(DocumentPath);
    }
    public string DocumentImagePath(Guid userId, Guid docId)
    {
        string DocumentImageFullPath = Path.Combine(DocumentDirectory(userId, docId).FullName, "image");
        //return Path.GetRelativePath(_rootPath, DocumentImageFullPath);
        return DocumentImageFullPath;
    }
    public async Task<SaveFile_ResultModel> SaveDocumentImage(Guid userId, Guid docId, IFormFile imageFile)
    {
        string imagePath = DocumentImagePath(userId, docId);
        using (FileStream fs = System.IO.File.Create(imagePath))
        {
            await imageFile.CopyToAsync(fs);
        }
        return new SaveFile_ResultModel()
        {
            SizeKB = Math.Ceiling(imageFile.Length / 1024m),
            ValidName = "image"
        };
    }
    public void DeleteDocumentImage(Guid userId, Guid docId)
    {
        string imagePath = DocumentImagePath(userId, docId);
        if (File.Exists(imagePath))
        {
            File.Delete(imagePath);
        }
    }


    // ********** Element **********
    public DirectoryInfo ElementDirectory(Guid userId, Guid elmntId)
    {
        string ElementPath =
        Path.Combine(_storagePath, userId.ToString("D"), "Elements", elmntId.ToString("D"));
        return Directory.CreateDirectory(ElementPath);
    }
    public string ElementFilePath(Guid userId, Guid elmntId, string fileName)
    {
        string validFileName = GetValidFileName(fileName);
        string ElementFileFullPath = Path.Combine(ElementDirectory(userId, elmntId).FullName, validFileName);
        //return Path.GetRelativePath(_rootPath, ElementFileFullPath);
        return ElementFileFullPath;
    }
    public async Task<SaveFile_ResultModel> SaveElementFile(Guid userId, Guid elmntId, string validFileName, IFormFile chunkFileData)
    {
        string filePath = ElementFilePath(userId, elmntId, validFileName);
        string validatedFileName = Path.GetFileName(filePath);
        if (validatedFileName == validFileName)
        {
            using (FileStream fs = new FileStream(filePath, FileMode.Append, FileAccess.Write))
            {
                await chunkFileData.CopyToAsync(fs);
            }
        }
        FileInfo fileInfo = new FileInfo(filePath);
        return new SaveFile_ResultModel()
        {
            SizeKB = fileInfo.Exists ? Math.Ceiling(fileInfo.Length / 1024m) : 0,
            ValidName = validatedFileName,
        };
    }
    public void DeleteElementDirectory(Guid userId, Guid elmntId)
    {
        string ElementPath =
        Path.Combine(_storagePath, userId.ToString("D"), "Elements", elmntId.ToString("D"));
        if (Directory.Exists(ElementPath))
        {
            Directory.Delete(ElementPath, true);
        }
    }






    // ******************* Valid File Name *******************

    public string GetValidFileName(string rawFileName, int maxLength = 36)
    {
        // 1. Strip directory info and remove invalid OS characters
        string fileName = Path.GetFileName(rawFileName);
        char[] invalidChars = Path.GetInvalidFileNameChars();
        string cleanName = string.Concat(fileName.Where(ch => !invalidChars.Contains(ch)));

        // 2. Fallback if the name is empty or just dots
        if (string.IsNullOrWhiteSpace(cleanName) || cleanName.Trim('.').Length == 0)
        {
            return "file";
        }

        // 3. Return early if it already fits within the limit
        if (cleanName.Length <= maxLength)
        {
            return cleanName;
        }

        // 4. Separate the base name and extension so the extension isn't cut off
        string extension = Path.GetExtension(cleanName);
        string nameWithoutExt = Path.GetFileNameWithoutExtension(cleanName);

        // Calculate how many characters are left for the base name
        int maxBaseLength = maxLength - extension.Length;

        // Edge case: If the extension itself is >= 24 characters, just hard-truncate
        if (maxBaseLength <= 0)
        {
            return cleanName.Substring(0, maxLength);
        }

        // 5. Truncate the base name and reattach the extension
        string truncatedName = nameWithoutExt.Substring(0, maxBaseLength);
        return $"{truncatedName}{extension}";
    }

}

public class SaveFile_ResultModel
{
    public decimal SizeKB { get; set; }
    public string ValidName { get; set; } = null!;
}