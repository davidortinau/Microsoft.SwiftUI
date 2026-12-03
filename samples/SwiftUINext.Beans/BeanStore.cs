using BaristaNotes.Core.Data;
using BaristaNotes.Core.Data.CompiledModels;
using BaristaNotes.Core.Data.Repositories;
using BaristaNotes.Core.Services;
using BaristaNotes.Core.Services.DTOs;
using BaristaNotes.Core.Services.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace SwiftUINext.Beans;

internal sealed class BeanStore
{
    private readonly string _databasePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "swiftui-next-beans.db");

    public async Task<IReadOnlyList<BeanDto>> LoadAsync()
    {
        using var context = CreateContext();
        await context.Database.EnsureCreatedAsync();
        return await Service(context).GetAllActiveBeansAsync();
    }

    public async Task<BeanDto?> GetBeanAsync(int id)
    {
        using var context = CreateContext();
        return await Service(context).GetBeanWithRatingsAsync(id);
    }

    public async Task<BeanDto> UpdateAsync(BeanDraft draft)
    {
        using var context = CreateContext();
        return await Workflow(context).UpdateAsync(draft);
    }

    public async Task<BeanDto> CreateAsync(BeanDraft draft)
    {
        using var context = CreateContext();
        var result = await Service(context).CreateBeanAsync(draft.ToCreateDto());
        if (!result.Success || result.Data is null)
            throw new InvalidOperationException(result.ErrorMessage ?? "The bean was not saved.");
        return result.Data;
    }

    // BaristaNotes deletes beans with a soft delete (IsDeleted). The list shows active beans only.
    public async Task<bool> DeleteAsync(int beanId)
    {
        using var context = CreateContext();
        await Workflow(context).DeleteAsync(beanId);
        return true;
    }

    private static BeanWorkflow Workflow(BaristaNotesContext context) => new(
        Service(context),
        new DataChangeNotifier(NullLogger<DataChangeNotifier>.Instance),
        NullLogger<BeanWorkflow>.Instance);

    public async Task<IReadOnlyList<BeanDto>> AddSamplesAsync()
    {
        using var context = CreateContext();
        var service = Service(context);
        var existing = await service.GetAllActiveBeansAsync();
        if (existing.Count != 0)
            return existing;

        var samples = new[]
        {
            new CreateBeanDto { Name = "Ethiopia Guji", Roaster = "Northstar Coffee", Origin = "Ethiopia", Notes = "Floral and citrus" },
            new CreateBeanDto { Name = "Colombia Huila", Roaster = "Fieldwork Roasters", Origin = "Colombia", Notes = "Chocolate and orange" },
            new CreateBeanDto { Name = "Sumatra Mandheling", Origin = "Indonesia", Notes = "Earthy and herbal" }
        };
        foreach (var sample in samples)
        {
            var result = await service.CreateBeanAsync(sample);
            if (!result.Success || result.Data is null)
                throw new InvalidOperationException(result.ErrorMessage ?? "The sample bean was not saved.");
        }
        return await service.GetAllActiveBeansAsync();
    }

    private BaristaNotesContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BaristaNotesContext>()
            .UseModel(BaristaNotesContextModel.Instance)
            .UseSqlite($"Data Source={_databasePath}")
            .Options;
        return new BaristaNotesContext(options);
    }

    private static BeanService Service(BaristaNotesContext context) =>
        new(new BeanRepository(context), new RatingService(context));
}
