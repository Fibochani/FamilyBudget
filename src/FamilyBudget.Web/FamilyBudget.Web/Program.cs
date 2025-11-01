using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;


using FamilyBudget.Web.Data;
using FamilyBudget.Web.Models;





var builder = WebApplication.CreateBuilder(args);


builder.Services.AddDbContext<FamilyBudgetContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Auth/Login");
    options.Conventions.AllowAnonymousToPage("/Auth/Register");
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opt =>
    {
        opt.LoginPath = "/Auth/Login";
        opt.LogoutPath = "/Auth/Logout";
        opt.Cookie.HttpOnly = true;
        opt.SlidingExpiration = true;
    });

builder.Services.AddAntiforgery();

var app = builder.Build();


using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FamilyBudgetContext>();
    db.Database.Migrate();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.MapPost("/api/accounts", async ([FromBody] AccountDto dto, FamilyBudgetContext db, HttpContext ctx) =>
{
    if (!dto.IsValid(out var problem)) return Results.BadRequest(problem);
    var userId = ctx.User.GetUserId();
    var acct = new Account { Name = dto.Name!.Trim(), InitialBalance = dto.InitialBalance, UserId = userId };
    db.Accounts.Add(acct);
    await db.SaveChangesAsync();
    return Results.Ok(new { acct.Id, acct.Name, acct.InitialBalance });
}).RequireAuthorization();

app.MapGet("/api/accounts", async (FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var list = await db.Accounts.Where(a => a.UserId == userId)
        .Select(a => new { a.Id, a.Name, a.InitialBalance })
        .ToListAsync();
    return Results.Ok(list);
}).RequireAuthorization();

app.MapDelete("/api/accounts/{id:int}", async (int id, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var acct = await db.Accounts.Include(a => a.Transactions)
        .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
    if (acct == null) return Results.NotFound();
    if (acct.Transactions.Any())
        return Results.BadRequest(new ProblemDetails { Title = "Не може да се изтрие сметка с транзакции." });
    db.Accounts.Remove(acct);
    await db.SaveChangesAsync();
    return Results.Ok();
}).RequireAuthorization();


app.MapGet("/api/categories", async (int accountId, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var ok = await db.Accounts.AnyAsync(a => a.Id == accountId && a.UserId == userId);
    if (!ok) return Results.Forbid();
    var list = await db.Categories.Where(c => c.AccountId == accountId)
        .Select(c => new { c.Id, c.Name, c.IsIncome }).ToListAsync();
    return Results.Ok(list);
}).RequireAuthorization();

app.MapPost("/api/categories", async ([FromBody] CategoryDto dto, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var acct = await db.Accounts.FirstOrDefaultAsync(a => a.Id == dto.AccountId && a.UserId == userId);
    if (acct == null) return Results.Forbid();
    if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Length > 60 || dto.Name.Contains('<') || dto.Name.Contains('>'))
        return Results.BadRequest(new ProblemDetails { Title = "Невалидно име" });
    var c = new Category { AccountId = dto.AccountId, Name = dto.Name.Trim(), IsIncome = dto.IsIncome };
    db.Categories.Add(c); await db.SaveChangesAsync();
    return Results.Ok(new { c.Id, c.Name, c.IsIncome });
}).RequireAuthorization();

app.MapDelete("/api/categories/{id:int}", async (int id, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var cat = await db.Categories.Include(x => x.Account)
        .FirstOrDefaultAsync(c => c.Id == id && c.Account.UserId == userId);
    if (cat == null) return Results.NotFound();
    var used = await db.Transactions.AnyAsync(t => t.CategoryId == id);
    if (used) return Results.BadRequest(new ProblemDetails { Title = "Категорията се използва от транзакции." });
    db.Categories.Remove(cat); await db.SaveChangesAsync();
    return Results.Ok();
}).RequireAuthorization();

app.MapGet("/api/transactions", async (int? year, int? month, int? take, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var q = db.Transactions.Where(t => t.Account.UserId == userId);
    if (year.HasValue && month.HasValue)
    {
        var from = new DateTime(year.Value, month.Value, 1);
        var to = from.AddMonths(1);
        q = q.Where(t => t.Date >= from && t.Date < to);
    }
    q = q.OrderByDescending(t => t.Date);
    if (take.HasValue && take.Value > 0) q = q.Take(take.Value);
    var list = await q.Select(t => new
    {
        t.Id,
        t.Date,
        t.Amount,
        t.Note,
        accountName = t.Account.Name,
        categoryName = t.Category.Name
    }).ToListAsync();
    return Results.Ok(list);
}).RequireAuthorization();

app.MapPost("/api/transactions", async ([FromBody] TransactionDto dto, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var acct = await db.Accounts.FirstOrDefaultAsync(a => a.Id == dto.AccountId && a.UserId == userId);
    if (acct == null) return Results.Forbid();
    var cat = await db.Categories.FirstOrDefaultAsync(c => c.Id == dto.CategoryId && c.AccountId == dto.AccountId);
    if (cat == null) return Results.BadRequest(new ProblemDetails { Title = "Невалидна категория" });
    if (dto.Amount <= 0 || dto.Amount > 100000000) return Results.BadRequest(new ProblemDetails { Title = "Невалидна сума" });
    if (dto.Note != null && (dto.Note.Length > 120 || dto.Note.Contains('<') || dto.Note.Contains('>')))
        return Results.BadRequest(new ProblemDetails { Title = "Невалидна бележка" });
    var tr = new Transaction { AccountId = dto.AccountId, CategoryId = dto.CategoryId, Amount = dto.Amount, Date = dto.Date, Note = dto.Note?.Trim() };
    db.Transactions.Add(tr); await db.SaveChangesAsync();
    return Results.Ok(new { tr.Id });
}).RequireAuthorization();

app.MapDelete("/api/transactions/{id:int}", async (int id, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var tr = await db.Transactions.Include(t => t.Account)
        .FirstOrDefaultAsync(t => t.Id == id && t.Account.UserId == userId);
    if (tr == null) return Results.NotFound();
    db.Transactions.Remove(tr); await db.SaveChangesAsync();
    return Results.Ok();
}).RequireAuthorization();


app.MapGet("/api/stats/monthly-balance", async (int months, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    months = months <= 0 ? 6 : months;
    var end = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
    var labels = new List<string>();
    var values = new List<decimal>();
    for (int i = months - 1; i >= 0; i--)
    {
        var from = end.AddMonths(-i);
        var to = from.AddMonths(1);
        labels.Add(from.ToString("yyyy-MM"));
        var sum = await db.Transactions
            .Where(t => t.Account.UserId == userId && t.Date >= from && t.Date < to)
            .SumAsync(t => t.Amount);
        values.Add(sum);
    }
    return Results.Ok(new { labels, values });
}).RequireAuthorization();

app.MapGet("/api/export/csv", async (FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var rows = await db.Transactions
        .Where(t => t.Account.UserId == userId)
        .Select(t => new { t.Date, Account = t.Account.Name, Category = t.Category.Name, t.Amount })
        .OrderByDescending(t => t.Date)
        .ToListAsync();

    var sb = new StringBuilder();
    sb.AppendLine("Date,Account,Category,Amount");
    foreach (var r in rows) sb.AppendLine($"{r.Date:yyyy-MM-dd},{r.Account},{r.Category},{r.Amount}");
    return Results.Ok(new { csv = sb.ToString() });
}).RequireAuthorization();

app.MapGet("/api/export/rows", async (FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var rows = await db.Transactions
        .Where(t => t.Account.UserId == userId)
        .Select(t => new { date = t.Date, account = t.Account.Name, category = t.Category.Name, amount = t.Amount })
        .OrderByDescending(t => t.date)
        .ToListAsync();
    return Results.Ok(rows);
}).RequireAuthorization();


app.MapGet("/api/accounts/{accountId:int}/balance", async (int accountId, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var acct = await db.Accounts.FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId);
    if (acct == null) return Results.Forbid();

    var signed = await db.Transactions
        .Where(t => t.AccountId == accountId)
        .Select(t => new { t.Amount, t.Category.IsIncome })
        .ToListAsync();

    var sum = signed.Sum(x => x.IsIncome ? x.Amount : -x.Amount);
    var balance = acct.InitialBalance + sum;
    return Results.Ok(new { balance });
}).RequireAuthorization();


app.MapGet("/api/stats/income-expense", async (DateTime from, DateTime to, int? accountId, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();

    var fromDate = from.Date;
    var toExclusive = to.Date.AddDays(1);

    var q = db.Transactions.Where(t => t.Account.UserId == userId &&
                                       t.Date >= fromDate && t.Date < toExclusive);
    if (accountId.HasValue) q = q.Where(t => t.AccountId == accountId.Value);

    var data = await q
        .Select(t => new { Year = t.Date.Year, Month = t.Date.Month, t.Amount, t.Category.IsIncome })
        .GroupBy(x => new { x.Year, x.Month })
        .Select(g => new
        {
            y = g.Key.Year,
            m = g.Key.Month,
            income = g.Where(x => x.IsIncome).Sum(x => x.Amount),
            expense = g.Where(x => !x.IsIncome).Sum(x => x.Amount)
        })
        .OrderBy(x => x.y).ThenBy(x => x.m)
        .ToListAsync();

    var labels = data.Select(d => $"{d.y}-{d.m:00}").ToList();
    var incomes = data.Select(d => d.income).ToList();
    var expenses = data.Select(d => d.expense).ToList();

    return Results.Ok(new { labels, incomes, expenses });
}).RequireAuthorization();



app.MapPost("/api/auth/register", async (HttpContext ctx, FamilyBudgetContext db) =>
{
    var form = await ctx.Request.ReadFormAsync();
    var username = form["username"].ToString().Trim();
    var password = form["password"].ToString();

    if (string.IsNullOrWhiteSpace(username) || username.Length > 100 || username.Contains('<') || username.Contains('>'))
        return Results.BadRequest(new ProblemDetails { Title = "Невалидно потребителско име" });
    if (password.Length < 6)
        return Results.BadRequest(new ProblemDetails { Title = "Парола поне 6 символа" });
    if (await db.Users.AnyAsync(u => u.Username == username))
        return Results.BadRequest(new ProblemDetails { Title = "Името е заето" });

    CreatePasswordHash(password, out var hash, out var salt);
    var user = new ApplicationUser { Username = username, PasswordHash = hash, PasswordSalt = salt };
    db.Users.Add(user);
    await db.SaveChangesAsync();

    await SignIn(ctx, user);
    return Results.Redirect("/Dashboard");
}).AllowAnonymous();

app.MapPost("/api/auth/login", async (HttpContext ctx, FamilyBudgetContext db) =>
{
    var form = await ctx.Request.ReadFormAsync();
    var username = form["username"].ToString().Trim();
    var password = form["password"].ToString();

    var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
    if (user == null || !Verify(password, user.PasswordHash, user.PasswordSalt))
        return Results.BadRequest(new ProblemDetails { Title = "Невалидни данни" });

    await SignIn(ctx, user);
    return Results.Redirect("/Dashboard");
}).AllowAnonymous();

app.MapPost("/Auth/Logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync();
    return Results.Redirect("/Auth/Login");
});


static void CreatePasswordHash(string password, out byte[] hash, out byte[] salt)
{
    salt = RandomNumberGenerator.GetBytes(16);
    using var hmac = new Rfc2898DeriveBytes(
        Encoding.UTF8.GetBytes(password),
        salt,
        100_000,
        HashAlgorithmName.SHA256);
    hash = hmac.GetBytes(32);
}

static bool Verify(string password, byte[] hash, byte[] salt)
{
    using var hmac = new Rfc2898DeriveBytes(
        Encoding.UTF8.GetBytes(password),
        salt,
        100_000,
        HashAlgorithmName.SHA256);
    return hmac.GetBytes(32).SequenceEqual(hash);
}

static async Task SignIn(HttpContext ctx, ApplicationUser user)
{
    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username)
    };
    var id = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await ctx.SignInAsync(new ClaimsPrincipal(id));
}

app.MapPost("/api/transfers", async ([FromBody] TransferDto dto, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();

    if (dto.FromAccountId == dto.ToAccountId)
        return Results.BadRequest(new ProblemDetails { Title = "Избери различни сметки" });
    if (dto.Amount <= 0 || dto.Amount > 100000000)
        return Results.BadRequest(new ProblemDetails { Title = "Невалидна сума" });
    if (dto.Note != null && (dto.Note.Length > 120 || dto.Note.Contains('<') || dto.Note.Contains('>')))
        return Results.BadRequest(new ProblemDetails { Title = "Невалидна бележка" });

    var fromAcc = await db.Accounts.FirstOrDefaultAsync(a => a.Id == dto.FromAccountId && a.UserId == userId);
    var toAcc = await db.Accounts.FirstOrDefaultAsync(a => a.Id == dto.ToAccountId && a.UserId == userId);
    if (fromAcc == null || toAcc == null) return Results.Forbid();

    async Task<Category> EnsureCat(int accountId, bool isIncome)
    {
        var c = await db.Categories.FirstOrDefaultAsync(x =>
            x.AccountId == accountId && x.IsIncome == isIncome && x.Name == "Трансфер");
        if (c != null) return c;
        c = new Category { AccountId = accountId, IsIncome = isIncome, Name = "Трансфер" };
        db.Categories.Add(c);
        await db.SaveChangesAsync();
        return c;
    }

    var outCat = await EnsureCat(dto.FromAccountId, isIncome: false);
    var inCat = await EnsureCat(dto.ToAccountId, isIncome: true);

    var autoNoteTransfers = $"От {fromAcc.Name} към {toAcc.Name}";
    var outNote = string.IsNullOrWhiteSpace(dto.Note) ? $"Трансфер към {toAcc.Name}" : dto.Note.Trim();
    var inNote = string.IsNullOrWhiteSpace(dto.Note) ? $"Трансфер от {fromAcc.Name}" : dto.Note.Trim();

    using var tx = await db.Database.BeginTransactionAsync();

    var tOut = new Transaction
    {
        AccountId = dto.FromAccountId,
        CategoryId = outCat.Id,
        Amount = dto.Amount,
        Date = dto.Date,
        Note = outNote
    };
    var tIn = new Transaction
    {
        AccountId = dto.ToAccountId,
        CategoryId = inCat.Id,
        Amount = dto.Amount,
        Date = dto.Date,
        Note = inNote
    };

    db.Transactions.AddRange(tOut, tIn);
    await db.SaveChangesAsync();

    var tr = new Transfer
    {
        FromAccountId = dto.FromAccountId,
        ToAccountId = dto.ToAccountId,
        Amount = dto.Amount,
        Date = dto.Date,
        Note = string.IsNullOrWhiteSpace(dto.Note) ? autoNoteTransfers : dto.Note.Trim()
    };
    db.Transfers.Add(tr);
    await db.SaveChangesAsync();

    await tx.CommitAsync();

    return Results.Ok(new { tr.Id });
}).RequireAuthorization();

app.MapGet("/api/transfers", async (int? take, FamilyBudgetContext db, HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();

    IQueryable<Transfer> q = db.Transfers
        .Where(t =>
            db.Accounts.Any(a => a.Id == t.FromAccountId && a.UserId == userId) ||
            db.Accounts.Any(a => a.Id == t.ToAccountId && a.UserId == userId));

    if (take.HasValue && take.Value > 0)
        q = q.OrderByDescending(t => t.Date).Take(take.Value);
    else
        q = q.OrderByDescending(t => t.Date);

    var list = await q
        .Join(db.Accounts, t => t.FromAccountId, a => a.Id, (t, fromAcc) => new { t, fromAcc })
        .Join(db.Accounts, x => x.t.ToAccountId, a => a.Id, (x, toAcc) => new
        {
            x.t.Id,
            x.t.Date,
            x.t.Amount,
            x.t.Note,
            From = x.fromAcc.Name,
            To = toAcc.Name
        })
        .ToListAsync();

    return Results.Ok(list);
}).RequireAuthorization();

app.MapGet("/api/reports/monthly-pdf", async (
    DateTime from,
    DateTime to,
    int? accountId,
    FamilyBudgetContext db,
    HttpContext ctx) =>
{
    var userId = ctx.User.GetUserId();
    var fromDate = from.Date;
    var toExclusive = to.Date.AddDays(1);

    var q = db.Transactions
        .Where(t => t.Account.UserId == userId &&
                    t.Date >= fromDate && t.Date < toExclusive);

    if (accountId.HasValue)
        q = q.Where(t => t.AccountId == accountId.Value);

    var data = await q
        .Select(t => new { t.Date.Year, t.Date.Month, t.Amount, t.Category.IsIncome })
        .GroupBy(x => new { x.Year, x.Month })
        .Select(g => new
        {
            Year = g.Key.Year,
            Month = g.Key.Month,
            Income = g.Where(x => x.IsIncome).Sum(x => x.Amount),
            Expense = g.Where(x => !x.IsIncome).Sum(x => x.Amount)
        })
        .OrderBy(x => x.Year).ThenBy(x => x.Month)
        .ToListAsync();

    string accountName = "Всички сметки";
    if (accountId.HasValue)
    {
        var acc = await db.Accounts
            .Where(a => a.UserId == userId && a.Id == accountId.Value)
            .Select(a => a.Name)
            .FirstOrDefaultAsync();

        if (!string.IsNullOrWhiteSpace(acc))
            accountName = acc!;
    }

    var rows = data.Select(d => new
    {
        MonthLabel = $"{d.Year}-{d.Month:00}",
        Income = d.Income,
        Expense = d.Expense,
        Balance = d.Income - d.Expense
    }).ToList();

    var totalIncome = rows.Sum(r => r.Income);
    var totalExpense = rows.Sum(r => r.Expense);
    var totalBalance = rows.Sum(r => r.Balance);

    var ms = new MemoryStream();

    Document.Create(container =>
    {
        container.Page(page =>
        {
            page.Margin(36);
            page.Size(PageSizes.A4);
            page.DefaultTextStyle(x => x.FontSize(11));

            page.Header().Row(r =>
            {
                r.RelativeItem().Column(c =>
                {
                    c.Item().Text("Месечни отчети").FontSize(20).SemiBold();
                    c.Item().Text($"Период: {fromDate:yyyy-MM-dd} – {toExclusive.AddDays(-1):yyyy-MM-dd}");
                    c.Item().Text($"Сметка: {accountName}");
                });
            });

            page.Content().Column(col =>
            {
                col.Spacing(10);

                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(90);
                        c.RelativeColumn();
                        c.RelativeColumn();
                        c.RelativeColumn();
                    });

                    t.Header(h =>
                    {
                        h.Cell().Element(CellHeader).Text("Месец");
                        h.Cell().Element(CellHeader).Text("Приходи");
                        h.Cell().Element(CellHeader).Text("Разходи");
                        h.Cell().Element(CellHeader).Text("Баланс");
                    });

                    foreach (var r in rows)
                    {
                        t.Cell().Element(CellBody).Text(r.MonthLabel);
                        t.Cell().Element(CellBody).Text(r.Income.ToString("0.00"));
                        t.Cell().Element(CellBody).Text(r.Expense.ToString("0.00"));
                        t.Cell().Element(CellBody).Text(r.Balance.ToString("0.00"));
                    }

                    t.Cell().ColumnSpan(1).Element(CellFooter).Text("Общо");
                    t.Cell().Element(CellFooter).Text(totalIncome.ToString("0.00"));
                    t.Cell().Element(CellFooter).Text(totalExpense.ToString("0.00"));
                    t.Cell().Element(CellFooter).Text(totalBalance.ToString("0.00"));

                    IContainer CellHeader(IContainer x) => x
                        .BorderBottom(1)
                        .BorderColor(Colors.Grey.Lighten2)
                        .PaddingVertical(6)
                        .DefaultTextStyle(s => s.SemiBold());

                    IContainer CellBody(IContainer x) => x
                        .PaddingVertical(4);

                    IContainer CellFooter(IContainer x) => x
                        .PaddingVertical(6)
                        .BorderTop(1)
                        .BorderColor(Colors.Grey.Lighten2)
                        .DefaultTextStyle(s => s.SemiBold());
                });

                col.Item().Text(txt =>
                {
                    txt.Span("Общо приходи: ").SemiBold();
                    txt.Span(totalIncome.ToString("0.00")).FontColor("#2e7d32");
                    txt.Span("   |   Общо разходи: ").SemiBold();
                    txt.Span(totalExpense.ToString("0.00")).FontColor("#d63384");
                    txt.Span("   |   Баланс: ").SemiBold();
                    txt.Span(totalBalance.ToString("0.00"));
                });
            });

            page.Footer().AlignRight().Text(t =>
            {
                t.Span("Създадено: ").SemiBold();
                t.Span(DateTime.Now.ToString("yyyy-MM-dd HH:mm"))
                .FontSize(9);
            });
        });
    })
    .GeneratePdf(ms);

    var pdfBytes = ms.ToArray();
    return Results.File(pdfBytes, "application/pdf", "MonthlyReports.pdf");
}).RequireAuthorization();



QuestPDF.Settings.License = LicenseType.Community;


app.Run();

record AccountDto(string? Name, decimal InitialBalance)
{
    public bool IsValid(out ProblemDetails problem)
    {
        problem = new ProblemDetails { Title = "Невалидни данни" };
        if (string.IsNullOrWhiteSpace(Name)) { problem.Detail = "Име е задължително"; return false; }
        if (Name!.Length > 60) { problem.Detail = "Име до 60 символа"; return false; }
        if (Name!.Contains('<') || Name.Contains('>')) { problem.Detail = "Без HTML тагове"; return false; }
        if (InitialBalance < 0) { problem.Detail = "Баланс >= 0"; return false; }
        return true;
    }
}
record CategoryDto(int AccountId, string? Name, bool IsIncome);
record TransactionDto(int AccountId, int CategoryId, decimal Amount, DateTime Date, string? Note);
record TransferDto(int FromAccountId, int ToAccountId, decimal Amount, DateTime Date, string? Note);

static class UserExt
{
    public static int GetUserId(this ClaimsPrincipal user)
        => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}