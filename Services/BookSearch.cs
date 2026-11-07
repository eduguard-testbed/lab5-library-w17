using Library.Models;

namespace Library.Services;

// Окремий клас для пошуку та сортування книг у функціональному стилі
public static class BookSearch
{
    public static IReadOnlyList<Book> Execute(
        IEnumerable<Book> books,
        string? text,
        int? year,
        string? genre,
        string sortBy = "title")
    {
        var filters = BuildFilters((text, year, genre));
        return books
            .WhereAll(filters)
            .SortWith(sortBy)
            .ToList();
    }

    // Формує набір предикатів Func<Book, bool> з кортежу параметрів пошуку
    public static Func<Book, bool>[] BuildFilters((string? Text, int? Year, string? Genre) criteria)
    {
        var predicates = new List<Func<Book, bool>>();

        if (!string.IsNullOrWhiteSpace(criteria.Text))
        {
            var query = criteria.Text.Trim();
            predicates.Add(book =>
                book.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                book.Author.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        if (criteria.Year is int targetYear)
        {
            predicates.Add(book => book.Year == targetYear);
        }

        if (!string.IsNullOrWhiteSpace(criteria.Genre))
        {
            var targetGenre = criteria.Genre.Trim();
            predicates.Add(book =>
                book.Genre.Equals(targetGenre, StringComparison.OrdinalIgnoreCase));
        }

        return predicates.ToArray();
    }

    // Метод розширення для послідовного застосування масиву предикатів
    public static IEnumerable<Book> WhereAll(
        this IEnumerable<Book> books,
        params Func<Book, bool>[] predicates)
    {
        if (predicates.Length == 0)
        {
            return books;
        }

        return books.Where(book => predicates.All(check => check(book)));
    }

    // Метод розширення для вибору сортування через pattern matching
    public static IEnumerable<Book> SortWith(this IEnumerable<Book> books, string? sortBy)
    {
        var normalized = sortBy?.Trim().ToLowerInvariant() ?? "title";

        Func<IEnumerable<Book>, IOrderedEnumerable<Book>> sorter = normalized switch
        {
            "author" or "автор" or "2" => seq =>
                seq.OrderBy(b => b.Author, StringComparer.OrdinalIgnoreCase)
                   .ThenBy(b => b.Title, StringComparer.OrdinalIgnoreCase),

            "year" or "рік" or "3" => seq =>
                seq.OrderBy(b => b.Year)
                   .ThenBy(b => b.Title, StringComparer.OrdinalIgnoreCase),

            "title" or "назва" or "1" or _ => seq =>
                seq.OrderBy(b => b.Title, StringComparer.OrdinalIgnoreCase)
                   .ThenBy(b => b.Author, StringComparer.OrdinalIgnoreCase)
        };

        return sorter(books);
    }

    // Повертає зведену інформацію про знайдену книгу у вигляді кортежу
    public static (string Isbn, string Title, string Author, int Year, string Genre) ToSummary(this Book book) =>
        (book.Isbn, book.Title, book.Author, book.Year, book.Genre);
}
