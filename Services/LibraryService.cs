using Library.Models;
using Library.Storage;

namespace Library.Services;

// Основний сервіс управління бібліотекою
public class LibraryService : ILibraryService
{
    private const int MaxBooksPerReader = 3;
    private const int LoanDurationDays = 14;
    private const decimal FinePerDay = 5m;

    private readonly IRepository _repository;
    private readonly LibraryData _data;
    private readonly LibraryStatistics _statistics = new();

    public LibraryService(IRepository repository)
    {
        _repository = repository;
        _data = _repository.Load();
    }

    // Заповнення початковими вигаданими даними, якщо база порожня
    public void SeedSampleDataIfEmpty()
    {
        if (_data.Books.Count > 0 || _data.Readers.Count > 0 || _data.Loans.Count > 0)
            return;

        _data.Books.AddRange(new[]
        {
            new Book { Isbn = "978-0-1000-0001-1", Title = "Тіні забутих алгоритмів", Author = "Марко Вербицький", Year = 2021, Genre = "Програмування", Copies = 3 },
            new Book { Isbn = "978-0-1000-0002-8", Title = "Хроніки Срібної Вежі", Author = "Олена Гайдук", Year = 2019, Genre = "Фентезі", Copies = 2 },
            new Book { Isbn = "978-0-1000-0003-5", Title = "Зоряний маршрут 404", Author = "Тарас Луговий", Year = 2023, Genre = "Фантастика", Copies = 4 },
            new Book { Isbn = "978-0-1000-0004-2", Title = "Таємниця старого архіву", Author = "Ірина Соколенко", Year = 2017, Genre = "Детектив", Copies = 2 },
            new Book { Isbn = "978-0-1000-0005-9", Title = "Основи баз даних", Author = "Марко Вербицький", Year = 2022, Genre = "Програмування", Copies = 2 }
        });

        DateTime today = DateTime.Today;
        _data.Readers.AddRange(new[]
        {
            new Reader { CardNumber = 101, FullName = "Коваленко Дмитро Сергійович", Phone = "+380001112233", RegisteredAt = today.AddMonths(-6) },
            new Reader { CardNumber = 102, FullName = "Савчук Наталія Ігорівна", Phone = "+380002223344", RegisteredAt = today.AddMonths(-4) },
            new Reader { CardNumber = 103, FullName = "Мельник Артем Олександрович", Phone = "+380003334455", RegisteredAt = today.AddMonths(-2) }
        });

        _data.Loans.AddRange(new[]
        {
            new Loan { Id = 1, Isbn = "978-0-1000-0001-1", CardNumber = 101, IssuedAt = today.AddDays(-25), DueAt = today.AddDays(-11), ReturnedAt = today.AddDays(-15) },
            new Loan { Id = 2, Isbn = "978-0-1000-0002-8", CardNumber = 101, IssuedAt = today.AddDays(-20), DueAt = today.AddDays(-6), ReturnedAt = null },
            new Loan { Id = 3, Isbn = "978-0-1000-0003-5", CardNumber = 102, IssuedAt = today.AddDays(-5), DueAt = today.AddDays(9), ReturnedAt = null },
            new Loan { Id = 4, Isbn = "978-0-1000-0001-1", CardNumber = 102, IssuedAt = today.AddDays(-40), DueAt = today.AddDays(-26), ReturnedAt = today.AddDays(-30) }
        });
        _repository.Save(_data);
    }

    public IReadOnlyList<Book> GetAllBooks() => _data.Books;
    public IReadOnlyList<Reader> GetAllReaders() => _data.Readers;
    public IReadOnlyList<Loan> GetAllLoans() => _data.Loans;

    public IReadOnlyList<Loan> GetActiveLoans()
    {
        List<Loan> active = new();
        foreach (Loan loan in _data.Loans)
        {
            if (!loan.IsReturned) active.Add(loan);
        }
        return active;
    }

    public Book? FindBookByIsbn(string isbn)
    {
        string target = isbn.Trim();
        foreach (Book book in _data.Books)
        {
            if (string.Equals(book.Isbn, target, StringComparison.OrdinalIgnoreCase))
                return book;
        }
        return null;
    }

    public Reader? FindReaderByCard(int cardNumber)
    {
        foreach (Reader reader in _data.Readers)
        {
            if (reader.CardNumber == cardNumber)
                return reader;
        }
        return null;
    }

    public int GetIssuedCopiesCount(string isbn)
    {
        int count = 0;
        string target = isbn.Trim();
        foreach (Loan loan in _data.Loans)
        {
            if (!loan.IsReturned && string.Equals(loan.Isbn, target, StringComparison.OrdinalIgnoreCase))
                count++;
        }
        return count;
    }

    public int GetAvailableCopies(string isbn)
    {
        Book? book = FindBookByIsbn(isbn);
        if (book == null) return 0;
        int available = book.Copies - GetIssuedCopiesCount(isbn);
        return available < 0 ? 0 : available;
    }

    public void AddBook(Book book)
    {
        ValidateBook(book);
        if (FindBookByIsbn(book.Isbn) != null)
            throw new InvalidOperationException($"Книга з ISBN '{book.Isbn}' вже існує.");

        _data.Books.Add(book);
        _repository.Save(_data);
    }

    public void UpdateBook(Book book)
    {
        ValidateBook(book);
        Book existing = FindBookByIsbn(book.Isbn)
            ?? throw new InvalidOperationException($"Книгу з ISBN '{book.Isbn}' не знайдено.");

        int issuedCount = GetIssuedCopiesCount(book.Isbn);
        if (book.Copies < issuedCount)
            throw new InvalidOperationException($"Не можна встановити менше примірників, ніж зараз видано ({issuedCount}).");

        existing.Title = book.Title.Trim();
        existing.Author = book.Author.Trim();
        existing.Year = book.Year;
        existing.Genre = book.Genre.Trim();
        existing.Copies = book.Copies;
        _repository.Save(_data);
    }

    public void RemoveBook(string isbn)
    {
        Book existing = FindBookByIsbn(isbn)
            ?? throw new InvalidOperationException($"Книгу з ISBN '{isbn}' не знайдено.");

        if (GetIssuedCopiesCount(isbn) > 0)
            throw new InvalidOperationException("Не можна видалити книгу, яка зараз видана читачам.");

        _data.Books.Remove(existing);
        _repository.Save(_data);
    }

    public void AddReader(Reader reader)
    {
        ValidateReader(reader);
        if (FindReaderByCard(reader.CardNumber) != null)
            throw new InvalidOperationException($"Читач із квитком #{reader.CardNumber} вже існує.");

        if (reader.RegisteredAt == default)
            reader.RegisteredAt = DateTime.Now;

        _data.Readers.Add(reader);
        _repository.Save(_data);
    }

    public void UpdateReader(Reader reader)
    {
        ValidateReader(reader);
        Reader existing = FindReaderByCard(reader.CardNumber)
            ?? throw new InvalidOperationException($"Читача з квитком #{reader.CardNumber} не знайдено.");

        existing.FullName = reader.FullName.Trim();
        existing.Phone = reader.Phone.Trim();
        if (reader.RegisteredAt != default)
            existing.RegisteredAt = reader.RegisteredAt;
        _repository.Save(_data);
    }

    public void RemoveReader(int cardNumber)
    {
        Reader existing = FindReaderByCard(cardNumber)
            ?? throw new InvalidOperationException($"Читача з квитком #{cardNumber} не знайдено.");

        if (GetReaderActiveLoansCount(cardNumber) > 0)
            throw new InvalidOperationException("Не можна видалити читача, у якого є неповернуті книги.");

        _data.Readers.Remove(existing);
        _repository.Save(_data);
    }

    public Loan IssueBook(string isbn, int cardNumber, DateTime now)
    {
        Book book = FindBookByIsbn(isbn)
            ?? throw new InvalidOperationException($"Книгу з ISBN '{isbn}' не знайдено.");
        Reader reader = FindReaderByCard(cardNumber)
            ?? throw new InvalidOperationException($"Читача з квитком #{cardNumber} не знайдено.");

        if (GetReaderActiveLoansCount(cardNumber) >= MaxBooksPerReader)
            throw new InvalidOperationException($"Читач не може мати більше {MaxBooksPerReader} книг одночасно.");

        if (GetAvailableCopies(book.Isbn) <= 0)
            throw new InvalidOperationException("Всі примірники цієї книги зараз видані.");

        Loan newLoan = new()
        {
            Id = GetNextLoanId(),
            Isbn = book.Isbn,
            CardNumber = reader.CardNumber,
            IssuedAt = now,
            DueAt = now.AddDays(LoanDurationDays),
            ReturnedAt = null
        };

        _data.Loans.Add(newLoan);
        _repository.Save(_data);
        return newLoan;
    }

    public decimal ReturnBook(int loanId, DateTime now)
    {
        Loan? target = null;
        foreach (Loan loan in _data.Loans)
        {
            if (loan.Id == loanId) { target = loan; break; }
        }

        if (target == null)
            throw new InvalidOperationException($"Видачу з ID {loanId} не знайдено.");
        if (target.IsReturned)
            throw new InvalidOperationException($"Книга за видачею #{loanId} вже повернута.");

        target.ReturnedAt = now;
        decimal fine = target.GetOverdueDays(now) * FinePerDay;
        _repository.Save(_data);
        return fine;
    }

    public IReadOnlyList<Book> SearchBooks(string? text, int? year, string? genre, string sortBy)
        => BookSearch.Execute(_data.Books, text, year, genre, sortBy);

    public List<PopularBookStat> GetTopPopularBooks(int count = 5)
        => _statistics.GetTopPopularBooks(_data, count);

    public List<OverdueReaderStat> GetOverdueReaders(DateTime currentDate)
        => _statistics.GetOverdueReaders(_data, currentDate);

    public double GetAverageLoanDurationDays()
        => _statistics.GetAverageLoanDurationDays(_data);

    public List<MonthlyLoanStat> GetMonthlyLoanCounts(int year)
        => _statistics.GetMonthlyLoanCounts(_data, year);

    private int GetReaderActiveLoansCount(int cardNumber)
    {
        int count = 0;
        foreach (Loan loan in _data.Loans)
        {
            if (loan.CardNumber == cardNumber && !loan.IsReturned) count++;
        }
        return count;
    }

    private int GetNextLoanId()
    {
        int maxId = 0;
        foreach (Loan loan in _data.Loans)
        {
            if (loan.Id > maxId) maxId = loan.Id;
        }
        return maxId + 1;
    }

    private static void ValidateBook(Book book)
    {
        if (string.IsNullOrWhiteSpace(book.Isbn)) throw new ArgumentException("ISBN не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(book.Title)) throw new ArgumentException("Назва не може бути порожньою.");
        if (string.IsNullOrWhiteSpace(book.Author)) throw new ArgumentException("Автор не може бути порожнім.");
        if (book.Year < 1000 || book.Year > DateTime.Now.Year + 1) throw new ArgumentException("Некоректний рік видання.");
        if (string.IsNullOrWhiteSpace(book.Genre)) throw new ArgumentException("Жанр не може бути порожнім.");
        if (book.Copies < 0) throw new ArgumentException("Кількість примірників не може бути від'ємною.");
    }

    private static void ValidateReader(Reader reader)
    {
        if (reader.CardNumber <= 0) throw new ArgumentException("Номер квитка має бути додатним.");
        if (string.IsNullOrWhiteSpace(reader.FullName)) throw new ArgumentException("ПІБ не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(reader.Phone)) throw new ArgumentException("Телефон не може бути порожнім.");
    }
}
