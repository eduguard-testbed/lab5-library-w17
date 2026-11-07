using System.Text;
using Library.Models;
using Library.Services;
using Library.Storage;

namespace Library;

public static class Program
{
    private static LibraryService _service = null!;

    public static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        IRepository repository = new JsonRepository("library_data.json");
        _service = new LibraryService(repository);
        _service.SeedSampleDataIfEmpty();

        Console.WriteLine("=== Система обліку бібліотеки ===");

        while (true)
        {
            Console.WriteLine("\n1. Книги\n2. Читачі\n3. Видача й повернення\n4. Пошук\n5. Статистика\n0. Вихід");
            Console.Write("> ");
            string? choice = Console.ReadLine()?.Trim();
            if (choice == "0") break;

            try
            {
                switch (choice)
                {
                    case "1": HandleBooksMenu(); break;
                    case "2": HandleReadersMenu(); break;
                    case "3": HandleLoansMenu(); break;
                    case "4": HandleSearchMenu(); break;
                    case "5": HandleStatisticsMenu(); break;
                    default: Console.WriteLine("Невідомий пункт меню."); break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка: {ex.Message}");
            }
        }
    }

    private static void HandleBooksMenu()
    {
        while (true)
        {
            Console.WriteLine("\n--- Книги ---\n1. Список\n2. Додати\n3. Редагувати\n4. Видалити\n0. Назад");
            Console.Write("> ");
            string? choice = Console.ReadLine()?.Trim();
            if (choice == "0") return;

            try
            {
                switch (choice)
                {
                    case "1": PrintAllBooks(); break;
                    case "2": AddBookUi(); break;
                    case "3": UpdateBookUi(); break;
                    case "4":
                        _service.RemoveBook(ReadRequiredString("ISBN книги для видалення: "));
                        Console.WriteLine("Книгу видалено.");
                        break;
                    default: Console.WriteLine("Невірний вибір."); break;
                }
            }
            catch (Exception ex) { Console.WriteLine($"Помилка: {ex.Message}"); }
        }
    }

    private static void PrintAllBooks()
    {
        IReadOnlyList<Book> books = _service.GetAllBooks();
        if (books.Count == 0) { Console.WriteLine("Книг поки немає."); return; }
        foreach (Book book in books)
            Console.WriteLine($"  {book} (доступно: {_service.GetAvailableCopies(book.Isbn)})");
    }

    private static void AddBookUi()
    {
        Book book = new()
        {
            Isbn = ReadRequiredString("ISBN: "),
            Title = ReadRequiredString("Назва: "),
            Author = ReadRequiredString("Автор: "),
            Year = ReadInt("Рік видання: "),
            Genre = ReadRequiredString("Жанр: "),
            Copies = ReadInt("Кількість примірників: ")
        };
        _service.AddBook(book);
        Console.WriteLine("Книгу додано.");
    }

    private static void UpdateBookUi()
    {
        string isbn = ReadRequiredString("ISBN книги для редагування: ");
        Book? existing = _service.FindBookByIsbn(isbn);
        if (existing == null) { Console.WriteLine("Книгу не знайдено."); return; }

        Console.WriteLine("Натисніть Enter, щоб лишити без змін.");
        Book updated = new()
        {
            Isbn = existing.Isbn,
            Title = ReadOptionalString($"Назва ({existing.Title}): ", existing.Title),
            Author = ReadOptionalString($"Автор ({existing.Author}): ", existing.Author),
            Year = ReadOptionalInt($"Рік ({existing.Year}): ", existing.Year),
            Genre = ReadOptionalString($"Жанр ({existing.Genre}): ", existing.Genre),
            Copies = ReadOptionalInt($"Примірники ({existing.Copies}): ", existing.Copies)
        };
        _service.UpdateBook(updated);
        Console.WriteLine("Дані книги оновлено.");
    }

    private static void HandleReadersMenu()
    {
        while (true)
        {
            Console.WriteLine("\n--- Читачі ---\n1. Список\n2. Додати\n3. Редагувати\n4. Видалити\n0. Назад");
            Console.Write("> ");
            string? choice = Console.ReadLine()?.Trim();
            if (choice == "0") return;

            try
            {
                switch (choice)
                {
                    case "1": PrintAllReaders(); break;
                    case "2": AddReaderUi(); break;
                    case "3": UpdateReaderUi(); break;
                    case "4":
                        _service.RemoveReader(ReadInt("Номер квитка для видалення: "));
                        Console.WriteLine("Читача видалено.");
                        break;
                    default: Console.WriteLine("Невірний вибір."); break;
                }
            }
            catch (Exception ex) { Console.WriteLine($"Помилка: {ex.Message}"); }
        }
    }

    private static void PrintAllReaders()
    {
        IReadOnlyList<Reader> readers = _service.GetAllReaders();
        if (readers.Count == 0) { Console.WriteLine("Читачів поки немає."); return; }
        foreach (Reader reader in readers)
            Console.WriteLine($"  {reader}");
    }

    private static void AddReaderUi()
    {
        Reader reader = new()
        {
            CardNumber = ReadInt("Номер квитка: "),
            FullName = ReadRequiredString("ПІБ: "),
            Phone = ReadRequiredString("Телефон: "),
            RegisteredAt = DateTime.Now
        };
        _service.AddReader(reader);
        Console.WriteLine("Читача зареєстровано.");
    }

    private static void UpdateReaderUi()
    {
        int cardNumber = ReadInt("Номер квитка для редагування: ");
        Reader? existing = _service.FindReaderByCard(cardNumber);
        if (existing == null) { Console.WriteLine("Читача не знайдено."); return; }

        Console.WriteLine("Натисніть Enter, щоб лишити без змін.");
        Reader updated = new()
        {
            CardNumber = existing.CardNumber,
            FullName = ReadOptionalString($"ПІБ ({existing.FullName}): ", existing.FullName),
            Phone = ReadOptionalString($"Телефон ({existing.Phone}): ", existing.Phone),
            RegisteredAt = existing.RegisteredAt
        };
        _service.UpdateReader(updated);
        Console.WriteLine("Дані читача оновлено.");
    }

    private static void HandleLoansMenu()
    {
        while (true)
        {
            Console.WriteLine("\n--- Видача й повернення ---\n1. Видати книгу\n2. Повернути книгу\n3. Активні видачі\n4. Уся історія\n0. Назад");
            Console.Write("> ");
            string? choice = Console.ReadLine()?.Trim();
            if (choice == "0") return;

            try
            {
                switch (choice)
                {
                    case "1":
                        Loan loan = _service.IssueBook(ReadRequiredString("ISBN книги: "), ReadInt("Номер квитка: "), DateTime.Now);
                        Console.WriteLine($"Книгу видано! ID видачі: {loan.Id}. Термін повернення: {loan.DueAt:dd.MM.yyyy}.");
                        break;
                    case "2":
                        decimal fine = _service.ReturnBook(ReadInt("ID видачі: "), DateTime.Now);
                        Console.WriteLine(fine > 0 ? $"Повернуто із простроченням. Штраф: {fine} грн." : "Книгу повернуто вчасно.");
                        break;
                    case "3": PrintLoans(_service.GetActiveLoans(), "Активних видач немає."); break;
                    case "4": PrintLoans(_service.GetAllLoans(), "Історія видач порожня."); break;
                    default: Console.WriteLine("Невірний вибір."); break;
                }
            }
            catch (Exception ex) { Console.WriteLine($"Помилка: {ex.Message}"); }
        }
    }

    private static void PrintLoans(IReadOnlyList<Loan> loans, string emptyMessage)
    {
        if (loans.Count == 0) { Console.WriteLine(emptyMessage); return; }
        DateTime today = DateTime.Now;
        foreach (Loan loan in loans)
        {
            string title = _service.FindBookByIsbn(loan.Isbn)?.Title ?? loan.Isbn;
            string reader = _service.FindReaderByCard(loan.CardNumber)?.FullName ?? $"#{loan.CardNumber}";
            string status = loan.IsReturned
                ? $"повернуто {loan.ReturnedAt:dd.MM.yyyy}"
                : (loan.IsOverdue(today) ? $"ПРОСТРОЧЕНО ({loan.GetOverdueDays(today)} дн.)" : "на руках");
            Console.WriteLine($"  ID {loan.Id}: \"{title}\" -> {reader} | до {loan.DueAt:dd.MM.yyyy} | {status}");
        }
    }

    private static void HandleSearchMenu()
    {
        Console.WriteLine("\n--- Пошук книг ---");
        Console.Write("Назва або автор (Enter — пропустити): ");
        string? text = Console.ReadLine();

        Console.Write("Рік (Enter — пропустити): ");
        string? yearStr = Console.ReadLine()?.Trim();
        int? year = int.TryParse(yearStr, out int parsedYear) ? parsedYear : null;
        if (!string.IsNullOrEmpty(yearStr) && year == null)
            Console.WriteLine("Некоректний рік, фільтр пропущено.");

        Console.Write("Жанр (Enter — пропустити): ");
        string? genre = Console.ReadLine();

        Console.Write("Сортувати (1 — назва, 2 — автор, 3 — рік): ");
        string sortBy = Console.ReadLine()?.Trim() switch { "2" => "author", "3" => "year", _ => "title" };

        IReadOnlyList<Book> found = _service.SearchBooks(text, year, genre, sortBy);
        if (found.Count == 0) { Console.WriteLine("Книг не знайдено."); return; }

        Console.WriteLine($"Знайдено: {found.Count}");
        foreach (Book book in found)
            Console.WriteLine($"  {book} (доступно: {_service.GetAvailableCopies(book.Isbn)})");
    }

    private static void HandleStatisticsMenu()
    {
        Console.WriteLine("\n--- Статистика ---");
        Console.WriteLine("1) Топ-5 найпопулярніших книг:");
        List<PopularBookStat> popular = _service.GetTopPopularBooks(5);
        if (popular.Count == 0) Console.WriteLine("  Видач ще не було.");
        for (int i = 0; i < popular.Count; i++)
            Console.WriteLine($"  {i + 1}. \"{popular[i].Book.Title}\" — {popular[i].LoanCount} видач");

        Console.WriteLine("2) Читачі з простроченням:");
        List<OverdueReaderStat> overdue = _service.GetOverdueReaders(DateTime.Now);
        if (overdue.Count == 0) Console.WriteLine("  Боржників немає.");
        foreach (OverdueReaderStat item in overdue)
            Console.WriteLine($"  Квиток #{item.Reader.CardNumber} ({item.Reader.FullName}): {item.OverdueBooksCount} кн., штраф {item.TotalFine} грн");

        Console.WriteLine($"3) Середня тривалість видачі: {_service.GetAverageLoanDurationDays()} дн.");

        int year = ReadOptionalInt($"4) Рік для звіту по місяцях ({DateTime.Now.Year}): ", DateTime.Now.Year);
        foreach (MonthlyLoanStat m in _service.GetMonthlyLoanCounts(year))
            Console.WriteLine($"  {m.MonthName,-10}: {m.Count}");
    }

    private static string ReadRequiredString(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(input)) return input.Trim();
            Console.WriteLine("Поле не може бути порожнім.");
        }
    }

    private static string ReadOptionalString(string prompt, string defaultValue)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();
        return string.IsNullOrWhiteSpace(input) ? defaultValue : input.Trim();
    }

    private static int ReadInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine()?.Trim(), out int value)) return value;
            Console.WriteLine("Введіть коректне ціле число.");
        }
    }

    private static int ReadOptionalInt(string prompt, int defaultValue)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(input)) return defaultValue;
            if (int.TryParse(input, out int value)) return value;
            Console.WriteLine("Некоректне число.");
        }
    }
}
