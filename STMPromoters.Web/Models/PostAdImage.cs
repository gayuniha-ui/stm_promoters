using System;
using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class PostAdImage
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PostAdSubmissionId { get; set; }
    public PostAdSubmission? PostAdSubmission { get; set; }

    public short ImageIndex { get; set; }

    [StringLength(255)]
    public string? FileName { get; set; }

    [StringLength(100)]
    public string? ContentType { get; set; }

    public byte[] Data { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
