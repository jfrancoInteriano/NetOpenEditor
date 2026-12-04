using Microsoft.Playwright;
using static NetOpenEditor.E2E.Tests.SampleServerFixture;

namespace NetOpenEditor.E2E.Tests;

/// <summary>
/// Deleting a line from the page (trash button or Ctrl+Delete) leaves the caret on the first
/// editable cell of the line that took its place, and the console stays clean. The row's own
/// button and inputs are gone by then, so nothing after the delete may depend on them.
/// </summary>
[Collection("sample")]
public sealed class RemoveRowFocusTests(SampleServerFixture server)
{
    private const string FirstEditable = "AccountId";

    private async Task<(IPage Page, List<string> Errors)> OpenWithThreeLinesAsync()
    {
        var page = await server.NewPageAsync("/journal/edit");
        var errors = CollectErrors(page);
        // The sample seeds two lines; a third one gives the delete a line in the middle.
        await page.EvaluateAsync("() => NetOpenEditor.get('journal-lines').addRow({ Description: 'Tercera' })");
        await Assertions.Expect(page.Locator("[data-noe-row]")).ToHaveCountAsync(4);
        return (page, errors);
    }

    [Fact]
    public async Task TrashOnAMiddleLine_FocusesTheLineThatTookItsPlace()
    {
        var (page, errors) = await OpenWithThreeLinesAsync();

        await page.Locator("[data-noe-row='1'] .noe-btn-remove").ClickAsync();
        await AfterNextTickAsync(page);

        Assert.Empty(errors);
        Assert.Equal("Tercera", await page.Locator(Cell(1, "Description")).InputValueAsync());
        await Assertions.Expect(page.Locator(Cell(1, FirstEditable))).ToBeFocusedAsync();
    }

    [Fact]
    public async Task TrashOnTheLastRealLine_FocusesTheEmptyLineBelow()
    {
        var page = await server.NewPageAsync("/journal/edit");
        var errors = CollectErrors(page);

        await page.Locator("[data-noe-row='1'] .noe-btn-remove").ClickAsync();
        await AfterNextTickAsync(page);

        Assert.Empty(errors);
        Assert.Contains("noe-row-phantom", await page.Locator("[data-noe-row='1']").GetAttributeAsync("class") ?? string.Empty);
        await Assertions.Expect(page.Locator(Cell(1, FirstEditable))).ToBeFocusedAsync();
    }

    [Fact]
    public async Task CtrlDelete_FocusesTheLineThatTookItsPlace()
    {
        var (page, errors) = await OpenWithThreeLinesAsync();

        await page.Locator(Cell(1, "Description")).FocusAsync();
        await page.Keyboard.PressAsync("Control+Delete");
        await AfterNextTickAsync(page);

        Assert.Empty(errors);
        Assert.Equal("Tercera", await page.Locator(Cell(1, "Description")).InputValueAsync());
        await Assertions.Expect(page.Locator(Cell(1, FirstEditable))).ToBeFocusedAsync();
    }
}
