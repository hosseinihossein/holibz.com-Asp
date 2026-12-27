namespace AspApp.Models;

public class Review_Review_InfoModel
{
    public int NumberOfLikes { get; set; }
    public bool ILiked { get; set; }

    public int NumberOfThumbsUp { get; set; }
    public bool IThumbUp { get; set; }

    public int NumberOfThumbsDown { get; set; }
    public bool IThumbDown { get; set; }

    public Review_StarRate_InfoModel StarRate { get; set; } = null!;

    public int NumberOfComments { get; set; }
}
public class Review_StarRate_InfoModel
{
    public int RateSum { get; set; }
    public int NumberOfRates { get; set; }
    public int MyRate { get; set; }
}
public class Review_Comment_Info
{
    public Guid ParentReviewId { get; set; }
    public string Text { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public Guid WriterId { get; set; }
    public bool IsPinned { get; set; }
    public Guid ReviewId { get; set; }
}