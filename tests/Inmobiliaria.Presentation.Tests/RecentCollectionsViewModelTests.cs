using Inmobiliaria.Domain.Collection;
using Inmobiliaria.Presentation.Recibos;
using Inmobiliaria.Presentation.Tests.Fakes;
using static Inmobiliaria.Presentation.Tests.CashDeskTestKit;

namespace Inmobiliaria.Presentation.Tests;

/// <summary>ui-de-cobranza spec Requirement 13 and design D19: the newest collections, and a pair by number.</summary>
public class RecentCollectionsViewModelTests
{
    private static RecentCollection Entry(long number, bool annulled, int minutesAgo = 0) =>
        new(Guid.NewGuid(), number, number + 1, "Perez, Maria", Period, Today,
            new DateTimeOffset(2026, 1, 15, 10, 30 - minutesAgo, 0, TimeSpan.FromHours(-3)), annulled);

    [Fact]
    public async Task TheList_ShowsTheNewest50_WithNumbersTenantDatesAndTheAnnulledFlag()
    {
        var reader = new FakeReciboReader { Recent = [Entry(31003, annulled: true), Entry(31001, annulled: false, minutesAgo: 5)] };
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);

        await recent.LoadCommand.ExecuteAsync(null);

        Assert.Equal([RecentCollectionsViewModel.Limit], reader.RecentLimits);
        Assert.Equal(50, RecentCollectionsViewModel.Limit);
        Assert.Equal(
            [
                ("N° 31003 / 31004", "Perez, Maria", "01/2026", "15/01/2026", "15/01/2026 10:30", "ANULADO"),
                ("N° 31001 / 31002", "Perez, Maria", "01/2026", "15/01/2026", "15/01/2026 10:25", ""),
            ],
            recent.Entries.Select(e => (e.NumbersText, e.Tenant, e.PeriodText, e.ReceivedOnText, e.RecordedText, e.AnnulledText)));
    }

    [Fact]
    public async Task OpeningAnEntry_ShowsBothRecibosAsIssued()
    {
        var reader = new FakeReciboReader();
        var entry = Entry(31001, annulled: false);
        reader.Payments[entry.CollectionId] = Issued(entry.CollectionId, 31001);
        reader.Recent = [entry];
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        await recent.LoadCommand.ExecuteAsync(null);

        await recent.OpenCommand.ExecuteAsync(recent.Entries.Single());

        Assert.Equal(["N° 31001", "N° 31002"], recent.Recibo!.Copies.Select(c => c.NumberText));
    }

    [Theory]
    [InlineData("31002", null)]
    [InlineData("99999", "No hay ningún recibo con el número 99999.")]
    public async Task FindingByNumber_ShowsThePairOrSaysNothingHasThatNumber(string number, string? message)
    {
        var reader = new FakeReciboReader();
        var id = Guid.NewGuid();
        reader.Payments[id] = Issued(id, 31001);
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask) { NumberText = number };

        await recent.FindCommand.ExecuteAsync(null);

        Assert.Equal(message, recent.FindMessage);
        Assert.Equal(message is null, recent.Recibo is not null);
    }

    [Fact]
    public async Task VoidingAnEntry_HandsItsCollectionToTheVoidingScreen()
    {
        var entry = Entry(31001, annulled: false);
        var handed = new List<Guid>();
        var recent = new RecentCollectionsViewModel(new FakeReciboReader { Recent = [entry] }, id =>
        {
            handed.Add(id);
            return Task.CompletedTask;
        });
        await recent.LoadCommand.ExecuteAsync(null);

        await recent.VoidCommand.ExecuteAsync(recent.Entries.Single());

        Assert.Equal([entry.CollectionId], handed);
    }

    /// <summary>Mateo's canvas "CajaRecientes": typing filters the 50 by either recibo number, as it is typed.</summary>
    [Fact]
    public async Task TypingANumber_FiltersTheListByEitherReciboNumber()
    {
        var reader = new FakeReciboReader { Recent = [Entry(31003, false), Entry(31001, false), Entry(32001, false)] };
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        await recent.LoadCommand.ExecuteAsync(null);
        Assert.Equal(3, recent.Shown.Count);

        recent.NumberText = "310";
        Assert.Equal(["N° 31003 / 31004", "N° 31001 / 31002"], recent.Shown.Select(e => e.NumbersText));
        Assert.Null(recent.ListMessage);

        recent.NumberText = " 31004 ";
        Assert.Equal(["N° 31003 / 31004"], recent.Shown.Select(e => e.NumbersText));

        recent.NumberText = "";
        Assert.Equal(3, recent.Shown.Count);
    }

    /// <summary>
    /// Tomás, 2026-11-30: at the counter the name is what is known, not the number. The search filters by tenant too, as the
    /// canvas does, without minding accents or capitals.
    /// </summary>
    [Theory]
    [InlineData("maria", 1)]
    [InlineData("PÉREZ", 1)]
    [InlineData("gomez, lu", 1)]
    [InlineData("ruiz", 0)]
    public async Task TypingAName_FiltersTheListByTenant(string typed, int shown)
    {
        RecentCollection Named(long number, string tenant) => Entry(number, false) with { Tenant = tenant };
        var reader = new FakeReciboReader { Recent = [Named(31001, "Pérez, María"), Named(31003, "Gómez, Luis")] };
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        await recent.LoadCommand.ExecuteAsync(null);

        recent.NumberText = typed;

        Assert.Equal(shown, recent.Shown.Count);
        Assert.Equal(
            shown == 0 ? "Entre los 50 más recientes no hay ningún cobro de \"ruiz\". Para uno anterior, búsquelo por número de recibo." : null,
            recent.ListMessage);
    }

    [Theory]
    [InlineData("999", "Entre los 50 más recientes no hay ningún recibo con el número 999. Presione Enter para buscarlo entre los anteriores.")]
    public async Task AFilterThatMatchesNothing_SaysWhatToDo(string typed, string message)
    {
        var reader = new FakeReciboReader { Recent = [Entry(31001, false)] };
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        await recent.LoadCommand.ExecuteAsync(null);

        recent.NumberText = typed;

        Assert.Empty(recent.Shown);
        Assert.Equal(message, recent.ListMessage);
    }

    /// <summary>
    /// Seen live (2026-11-30): after Enter found nothing, the list no longer says to press Enter, and typing again clears that
    /// answer, which spoke of a number no longer typed.
    /// </summary>
    [Fact]
    public async Task AfterEnterFindsNothing_OnlyThatAnswerShows_AndTypingAgainClearsIt()
    {
        var reader = new FakeReciboReader { Recent = [Entry(31001, false)] };
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        await recent.LoadCommand.ExecuteAsync(null);
        recent.NumberText = "999";

        await recent.FindCommand.ExecuteAsync(null);
        Assert.Equal("No hay ningún recibo con el número 999.", recent.FindMessage);
        Assert.Null(recent.ListMessage);

        recent.NumberText = "3100";
        Assert.Null(recent.FindMessage);
        Assert.Single(recent.Shown);
    }

    /// <summary>Seen live (2026-11-30): Enter on a name said "Escriba el número…"; the filter has already answered for a name.</summary>
    [Fact]
    public async Task EnterOnAName_LeavesTheFilterAsTheAnswer()
    {
        var reader = new FakeReciboReader { Recent = [Entry(31001, false)] };
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        await recent.LoadCommand.ExecuteAsync(null);
        recent.NumberText = "ruiz";
        var listMessage = recent.ListMessage;

        await recent.FindCommand.ExecuteAsync(null);

        Assert.Null(recent.FindMessage);
        Assert.Equal(listMessage, recent.ListMessage);
        Assert.Null(recent.Recibo);
    }

    [Fact]
    public async Task ReadingTheListAgain_KeepsTheFilter()
    {
        var reader = new FakeReciboReader { Recent = [Entry(31001, false)] };
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        await recent.LoadCommand.ExecuteAsync(null);
        recent.NumberText = "32";

        reader.Recent = [Entry(31001, false), Entry(32001, false)];
        await recent.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["N° 32001 / 32002"], recent.Shown.Select(e => e.NumbersText));
    }

    /// <summary>"Ver" shows the pair in place of the list; "Volver a la lista" brings the list back.</summary>
    [Fact]
    public async Task OpeningAnEntry_ShowsItInPlaceOfTheList_AndGoingBackShowsTheListAgain()
    {
        var reader = new FakeReciboReader();
        var entry = Entry(31001, annulled: false);
        reader.Payments[entry.CollectionId] = Issued(entry.CollectionId, 31001);
        reader.Recent = [entry];
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        await recent.LoadCommand.ExecuteAsync(null);
        Assert.False(recent.IsViewing);

        await recent.OpenCommand.ExecuteAsync(recent.Shown.Single());
        Assert.True(recent.IsViewing);

        recent.BackToListCommand.Execute(null);
        Assert.False(recent.IsViewing);
        Assert.Null(recent.Recibo);
        Assert.Single(recent.Shown);
    }

    /// <summary>The pair on screen can be handed to the voiding screen too, unless it is annulled.</summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task ThePairOnScreen_CanBeVoidedUnlessAnnulled(bool annulled, bool offered)
    {
        var reader = new FakeReciboReader();
        var id = Guid.NewGuid();
        reader.Payments[id] = Issued(id, 31001, annulled ? new AnnulmentRecord("error", "tomas", DateTimeOffset.UtcNow) : null);
        var handed = new List<Guid>();
        var recent = new RecentCollectionsViewModel(reader, collection =>
        {
            handed.Add(collection);
            return Task.CompletedTask;
        }) { NumberText = "31001" };
        await recent.FindCommand.ExecuteAsync(null);

        Assert.Equal(offered, recent.VoidShownCommand.CanExecute(null));
        if (offered)
        {
            await recent.VoidShownCommand.ExecuteAsync(null);
            Assert.Equal([id], handed);
        }
    }

    /// <summary>
    /// Task 6.0a (e), S4a review R3-anular-silently-noop-without-desk: with no voiding screen (invalid recargo
    /// terms, D16) the list does not offer "Anular".
    /// </summary>
    [Fact]
    public async Task WithoutAVoidingScreen_NoEntryOffersAnular()
    {
        var entry = Entry(31001, annulled: false);
        var recent = new RecentCollectionsViewModel(new FakeReciboReader { Recent = [entry] }, _ => Task.CompletedTask, canVoid: false);
        await recent.LoadCommand.ExecuteAsync(null);

        Assert.False(recent.VoidCommand.CanExecute(recent.Entries.Single()));
        Assert.False(recent.CanVoid);
    }
}
