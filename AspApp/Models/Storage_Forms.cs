using System.ComponentModel.DataAnnotations;

namespace AspApp.Models;

public class Storage_UserImage_FormModel
{
    public IFormFile UserImageFile { get; set; } = null!;
}
public class Storage_LibraryImage_FormModel
{
    [StringLength(36)]
    public string LibraryId { get; set; } = null!;
    public IFormFile ImageFile { get; set; } = null!;
}
public class Storage_ShelfImage_FormModel
{
    [StringLength(36)]
    public string ShelfId { get; set; } = null!;
    public IFormFile ImageFile { get; set; } = null!;
}
public class Storage_DocumentImage_FormModel
{
    [StringLength(36)]
    public string DocumentId { get; set; } = null!;
    public IFormFile ImageFile { get; set; } = null!;
}
public class Storage_ElementFile_FormModel
{
    public IFormFile ChunkBlob { get; set; } = null!;
    public string ElementId { get; set; } = null!;
    public string FileName { get; set; } = null!;
    public int ChunkIndex { get; set; }
    public int TotalChunks { get; set; }
}