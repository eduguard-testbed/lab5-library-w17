namespace Library.Models;

// Модель запису про видачу книги читачеві
public class Loan
{
    public int Id { get; set; }
    public string Isbn { get; set; } = "";
    public int CardNumber { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? ReturnedAt { get; set; }

    public bool IsReturned => ReturnedAt.HasValue;

    public bool IsOverdue(DateTime currentDate)
    {
        if (ReturnedAt.HasValue)
        {
            return ReturnedAt.Value.Date > DueAt.Date;
        }
        return currentDate.Date > DueAt.Date;
    }

    public int GetOverdueDays(DateTime currentDate)
    {
        DateTime compareDate = ReturnedAt.HasValue ? ReturnedAt.Value.Date : currentDate.Date;
        if (compareDate <= DueAt.Date)
        {
            return 0;
        }
        return (compareDate - DueAt.Date).Days;
    }
}
