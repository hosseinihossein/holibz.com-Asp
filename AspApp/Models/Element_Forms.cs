using System.ComponentModel.DataAnnotations;

namespace AspApp.Models;

public class Element_NewElement_FormModel
{
    public Guid ParentDocumentId { get; set; }

    [StringLength(60)]
    public string Type { get; set; } = null!;

    public int Order { get; set; }

    [StringLength(60, MinimumLength = 3)]
    public string? Title { get; set; }

    [StringLength(4000)]
    public string Value { get; set; } = null!;
}

public class Element_ElementFile_FormModel
{
    public IFormFile ChunkBlob { get; set; } = null!;
    public string ElementId { get; set; } = null!;
    public string FileName { get; set; } = null!;
    public int ChunkIndex { get; set; }
    public int TotalChunks { get; set; }
}

public class Element_Changes_FormModel
{
    public Guid ElementId { get; set; }
    public int? Order { get; set; }

    [StringLength(60)]
    public string? Title { get; set; }

    [StringLength(4000)]
    public string? Value { get; set; }
}
