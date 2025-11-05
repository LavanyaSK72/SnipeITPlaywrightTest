using Microsoft.Playwright;

namespace SnipeITPlaywrightTest;
public class SnipeITTests
{
    private IPlaywright _playwright;
    private IBrowser _browser;
    private IPage _page;

    [SetUp]
    public async Task Setup()
    {
        // Initialize Playwright and launch Chromium
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = false,
            SlowMo = 200
        });
        _page = await _browser.NewPageAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        await _browser.CloseAsync();
        _playwright.Dispose();
    }

    [Test]
    public async Task CreateAndCheckoutMacbookProAssetTest()
    {
        // Step 1: Login
        await LoginAsync("admin", "password");

        // Step 2: Navigate to Assets page
        await NavigateToAssetsAsync();

        // Step 3: Create a new asset
        string assetTag = await AddNewAssetAsync("Macbook Pro 13", "Ready to Deploy");

        // Step 4: Search and checkout the asset
        await CheckoutAssetAsync(assetTag);

        // Step 5: Verify asset details
        await VerifyAssetDetailsAsync(assetTag, "Macbook Pro 13");

        // Step 6: Verify checkout history
        await VerifyCheckoutHistoryAsync(assetTag);
    }

    #region  Helper Methods

    private async Task LoginAsync(string username, string password)
    {
        await _page.GotoAsync("https://demo.snipeitapp.com/login");
        await _page.FillAsync("#username", username);
        await _page.FillAsync("#password", password);
        await _page.ClickAsync("button[type='submit']");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    private async Task NavigateToAssetsAsync()
    {
        await _page.ClickAsync("a:has(div.dashboard.small-box.bg-teal)");
        await _page.WaitForURLAsync("**/hardware", new PageWaitForURLOptions { Timeout = 60000 });
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    private async Task<string> AddNewAssetAsync(string modelName, string status)
    {
        // Click Add button
        var addButton = _page.Locator("button[name='btnAdd']");
        await addButton.WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });
        await addButton.ClickAsync();

        // Wait for asset tag input
        var assetTagInput = _page.Locator("input[name='asset_tags[1]']");
        await assetTagInput.WaitForAsync();
        string assetTag = await assetTagInput.InputValueAsync();

        // Fill random serial number
        string serialNumber = $"SN{new Random().Next(100000, 999999)}";
        await _page.FillAsync("input[name='serials[1]']", serialNumber);

        // Select Model
        await SelectFromDropdownAsync("#model_select_id", modelName);

        // Select Status
        await SelectFromDropdownAsync("#status_select_id", status);

        // Save Asset
        var saveButton = _page.Locator("form#create-form button[name='submit']");
        await saveButton.ClickAsync();
        await _page.Locator("#success-notification .alert-success").WaitForAsync(new LocatorWaitForOptions { Timeout = 20000 });

        return assetTag;
    }

    private async Task SelectFromDropdownAsync(string selectId, string valueToSelect)
    {
        var dropdown = _page.Locator($"{selectId} + span.select2 span.select2-selection");
        await dropdown.ClickAsync();
        var searchInput = _page.Locator(".select2-container--open .select2-search__field");
        await searchInput.FillAsync(valueToSelect);
        await _page.Locator(".select2-results__option").First.ClickAsync();
    }

    private async Task CheckoutAssetAsync(string assetTag)
    {
        // Search asset
        var search = _page.Locator("input.search-input");
        await search.FillAsync(assetTag);
        await search.PressAsync("Enter");
        await _page.WaitForTimeoutAsync(5000);

        // Scroll horizontally
        await _page.EvaluateAsync(@"() => {
            const tableBody = document.querySelector('.fixed-table-body');
            if (tableBody) tableBody.scrollLeft = tableBody.scrollWidth;
        }");

        // Click checkout
        await _page.Locator("a[href*='/checkout']").ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(2000);

        // Fill asset name
        string assetName = $"Macbook Pro {DateTime.Now:yyyyMMddHHmmss}";
        await _page.FillAsync("#name", assetName);

        // Assign first user
        var userDropdown = _page.Locator("#assigned_user_select + span.select2 span.select2-selection");
        await userDropdown.ClickAsync();
        var firstUser = _page.Locator(".select2-results__option").First;
        await firstUser.WaitForAsync(new LocatorWaitForOptions { Timeout = 5000 });
        await firstUser.ClickAsync();
        await _page.WaitForTimeoutAsync(800);

        // Scroll and submit checkout
        await _page.EvaluateAsync("window.scrollTo(0, document.body.scrollHeight)");
        var checkOutButton = _page.Locator("#submit_button");
        await checkOutButton.WaitForAsync(new LocatorWaitForOptions { Timeout = 5000 });
        await checkOutButton.ClickAsync();
        await _page.Locator("#success-notification .alert-success").WaitForAsync(new LocatorWaitForOptions { Timeout = 8000 });
    }

    private async Task VerifyAssetDetailsAsync(string assetTag, string expectedModel)
    {
        var assetLink = _page.Locator($"a:has-text('{assetTag}')");
        await assetLink.WaitForAsync(new LocatorWaitForOptions { Timeout = 5000 });
        await assetLink.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(1000);

        string actualTag = await _page.Locator("span.js-copy-assettag").InnerTextAsync();
        string actualModel = (await _page.Locator("span.js-copy-model a").InnerTextAsync()).Trim();

        Assert.That(actualTag, Is.EqualTo(assetTag));
        Assert.That(actualModel, Does.Contain(expectedModel));
    }

    private async Task VerifyCheckoutHistoryAsync(string assetTag)
    {
        // Open History tab
        var historyTab = _page.Locator("ul.nav-tabs li a[href='#history']");
        await historyTab.WaitForAsync(new LocatorWaitForOptions { Timeout = 5000 });
        await historyTab.ClickAsync();

        var historyRows = _page.Locator("div.fixed-table-body table tbody tr:not(.no-records-found)");
        await historyRows.First.WaitForAsync(new LocatorWaitForOptions { Timeout = 10000 });

        int rowCount = await historyRows.CountAsync();
        bool checkoutFound = false;

        for (int i = 0; i < rowCount; i++)
        {
            var row = historyRows.Nth(i);
            string action = await row.Locator("td").Nth(3).InnerTextAsync();
            string item = await row.Locator("td").Nth(4).InnerTextAsync();

            if (action.Contains("checkout") && item.Contains(assetTag))
            {
                checkoutFound = true;
                break;
            }
        }

        await _page.WaitForTimeoutAsync(8000);
        Assert.That(checkoutFound, Is.True, $"No checkout record found in history for asset {assetTag}");
    }
    #endregion
}
