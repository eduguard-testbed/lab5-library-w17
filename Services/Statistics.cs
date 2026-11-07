using Library.Models;
using Library.Storage;

namespace Library.Services;

public class PopularBookStat
{
    public Book Book { get; set; } = new();
    public int LoanCount { get; set; }
}

public class OverdueReaderStat
{
    public Reader Reader { get; set; } = new();
    public int OverdueBooksCount { get; set; }
    public decimal TotalFine { get; set; }
}

public class MonthlyLoanStat
{
    public int Month { get; set; }
    public string MonthName { get; set; } = "";
    public int Count { get; set; }
}

// Клас для підрахунку статистики по бібліотеці
public class LibraryStatistics
{
    private const decimal FinePerDay = 5m;
    private static readonly string[] MonthNames =
    {
        "Січень", "Лютий", "Березень", "Квітень", "Травень", "Червень",
        "Липень", "Серпень", "Вересень", "Жовтень", "Листопад", "Грудень"
    };

    // 5 найпопулярніших книг за кількістю видач
    public List<PopularBookStat> GetTopPopularBooks(LibraryData data, int topCount = 5)
    {
        List<PopularBookStat> stats = new();
        foreach (Book book in data.Books)
        {
            int count = 0;
            foreach (Loan loan in data.Loans)
            {
                if (string.Equals(loan.Isbn, book.Isbn, StringComparison.OrdinalIgnoreCase))
                    count++;
            }
            if (count > 0)
                stats.Add(new PopularBookStat { Book = book, LoanCount = count });
        }

        for (int i = 0; i < stats.Count - 1; i++)
        {
            for (int j = 0; j < stats.Count - 1 - i; j++)
            {
                if (stats[j].LoanCount < stats[j + 1].LoanCount)
                    (stats[j], stats[j + 1]) = (stats[j + 1], stats[j]);
            }
        }

        List<PopularBookStat> result = new();
        for (int i = 0; i < stats.Count && i < topCount; i++)
            result.Add(stats[i]);
        return result;
    }

    // Читачі з простроченими активними книгами та загальною сумою штрафу
    public List<OverdueReaderStat> GetOverdueReaders(LibraryData data, DateTime currentDate)
    {
        List<OverdueReaderStat> result = new();
        foreach (Reader reader in data.Readers)
        {
            int overdueCount = 0;
            decimal fineSum = 0m;
            foreach (Loan loan in data.Loans)
            {
                if (loan.CardNumber == reader.CardNumber && !loan.IsReturned)
                {
                    int days = loan.GetOverdueDays(currentDate);
                    if (days > 0)
                    {
                        overdueCount++;
                        fineSum += days * FinePerDay;
                    }
                }
            }
            if (overdueCount > 0)
                result.Add(new OverdueReaderStat { Reader = reader, OverdueBooksCount = overdueCount, TotalFine = fineSum });
        }

        for (int i = 0; i < result.Count - 1; i++)
        {
            for (int j = 0; j < result.Count - 1 - i; j++)
            {
                if (result[j].TotalFine < result[j + 1].TotalFine)
                    (result[j], result[j + 1]) = (result[j + 1], result[j]);
            }
        }
        return result;
    }

    // Середня тривалість завершеної видачі в днях
    public double GetAverageLoanDurationDays(LibraryData data)
    {
        double totalDays = 0;
        int returnedCount = 0;
        foreach (Loan loan in data.Loans)
        {
            if (loan.ReturnedAt.HasValue)
            {
                double days = (loan.ReturnedAt.Value.Date - loan.IssuedAt.Date).TotalDays;
                totalDays += days < 0 ? 0 : days;
                returnedCount++;
            }
        }
        return returnedCount == 0 ? 0 : Math.Round(totalDays / returnedCount, 2);
    }

    // Кількість видач за кожен місяць вибраного року
    public List<MonthlyLoanStat> GetMonthlyLoanCounts(LibraryData data, int year)
    {
        int[] counts = new int[12];
        foreach (Loan loan in data.Loans)
        {
            if (loan.IssuedAt.Year == year)
                counts[loan.IssuedAt.Month - 1]++;
        }

        List<MonthlyLoanStat> result = new();
        for (int i = 0; i < 12; i++)
            result.Add(new MonthlyLoanStat { Month = i + 1, MonthName = MonthNames[i], Count = counts[i] });
        return result;
    }
}
