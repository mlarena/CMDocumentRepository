using CMDocumentRepository.Domain.Entities;
using CMDocumentRepository.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CMDocumentRepository.Infrastructure.Data;

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext context, ILogger? logger = null)
    {
        try
        {
            await context.Database.EnsureCreatedAsync();
            logger?.LogInformation("Database ensured");
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Database error");
            throw;
        }

        if (!await context.Users.AnyAsync())
        {
            var superAdmin = new User
            {
                Id = Guid.NewGuid(),
                UserName = "su",
                Email = "admin@system.local",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("1234567890"),
                FirstName = "Супер",
                LastName = "Администратор",
                Role = UserRole.SuperAdmin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(superAdmin);
            logger?.LogInformation("Created superadmin user");
        }

        if (!await context.DocumentTypes.AnyAsync())
        {
            var documentTypes = new List<DocumentType>
            {
                new() { Id = Guid.NewGuid(), Name = "Договор", Code = "ДОГ", IsSystem = true, CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Приказ", Code = "ПРИК", IsSystem = true, CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Акт", Code = "АКТ", IsSystem = true, CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Счёт", Code = "СЧЁТ", IsSystem = true, CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Накладная", Code = "НАКЛ", IsSystem = true, CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Техническая документация", Code = "ТЕХД", IsSystem = true, CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Протокол", Code = "ПРОТ", IsSystem = true, CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Отчёт", Code = "ОТЧЁТ", IsSystem = true, CreatedAt = DateTime.UtcNow }
            };

            context.DocumentTypes.AddRange(documentTypes);
            logger?.LogInformation("Created document types");
        }

        if (!await context.Categories.AnyAsync())
        {
            var categories = new List<Category>
            {
                new() { Id = Guid.NewGuid(), Name = "Финансовые", Code = "ФИН", CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Юридические", Code = "ЮРИ", CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Кадровые", Code = "КАДР", CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Технические", Code = "ТЕХН", CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Административные", Code = "АДМ", CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Name = "Маркетинговые", Code = "МАРК", CreatedAt = DateTime.UtcNow }
            };

            context.Categories.AddRange(categories);
            logger?.LogInformation("Created categories");
        }

        await context.SaveChangesAsync();
        logger?.LogInformation("Seed data saved");
    }

    /// <summary>
    /// Справочник организаций. Выполняется при каждом старте (идемпотентно).
    /// При первом создании существующие документы и задачи привязываются к первой организации.
    /// </summary>
    public static async Task SeedOrganizationsAsync(AppDbContext context, ILogger? logger = null)
    {
        if (await context.Organizations.AnyAsync())
            return;

        var km = new Organization
        {
            Id = Guid.NewGuid(),
            Name = "Комплексы мониторинга",
            ShortName = "КМ",
            Description = "Организация «Комплексы мониторинга» (КМ)",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var bsp = new Organization
        {
            Id = Guid.NewGuid(),
            Name = "БурСтройПроект",
            ShortName = "БСП",
            Description = "Организация «БурСтройПроект» (БСП)",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        context.Organizations.AddRange(km, bsp);
        await context.SaveChangesAsync();
        logger?.LogInformation("Created organizations: КМ, БСП");

        // Привязываем существующие документы и задачи к первой организации (scope)
        var docs = await context.Documents.Where(d => d.OrganizationId == null).ToListAsync();
        foreach (var doc in docs)
            doc.OrganizationId = km.Id;

        var tasks = await context.Tasks.Where(t => t.OrganizationId == null).ToListAsync();
        foreach (var task in tasks)
            task.OrganizationId = km.Id;

        if (docs.Count > 0 || tasks.Count > 0)
        {
            await context.SaveChangesAsync();
            logger?.LogInformation("Assigned {Docs} documents and {Tasks} tasks to organization КМ", docs.Count, tasks.Count);
        }
    }
}
