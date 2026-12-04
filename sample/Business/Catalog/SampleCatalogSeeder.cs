using System.Globalization;
using EPiServer.Commerce.Catalog.ContentTypes;
using EPiServer.Commerce.Catalog.Linking;
using EPiServer.Commerce.SpecializedProperties;
using EPiServer.DataAccess;
using EPiServer.Security;
using InspectInIndex.Sample.Models.Catalog;
using Mediachase.Commerce;
using Mediachase.Commerce.Catalog;
using Mediachase.Commerce.Inventory;
using Mediachase.Commerce.InventoryService;
using Mediachase.Commerce.Markets;
using Mediachase.Commerce.Pricing;

namespace InspectInIndex.Sample.Business.Catalog;

/// <summary>
/// Creates a small catalog with every kind of catalog content, so Search &amp; Navigation has
/// nodes, products, variants, bundles and packages to index: in English and Swedish, with
/// prices in two markets, stock in two warehouses and an entry in two categories.
/// </summary>
/// <remarks>
/// Safe to run on every start: content, markets and warehouses that exist (matched by code)
/// are left as they are, and prices and stock are only set on the entries it creates, so
/// changes made in the UI are kept. Delete an item to have it created again on the next start.
/// </remarks>
public class SampleCatalogSeeder
{
    public const string CatalogName = "Sample catalog";

    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en");
    private static readonly CultureInfo Swedish = CultureInfo.GetCultureInfo("sv");
    private static readonly MarketId SwedenMarketId = new("SE");
    private static readonly Currency Usd = new("USD");
    private static readonly Currency Sek = new("SEK");
    private static readonly DateTime AvailableFrom = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private const string DefaultWarehouseCode = "default";
    private const string StockholmWarehouseCode = "stockholm";

    private readonly IContentRepository _contentRepository;
    private readonly ReferenceConverter _referenceConverter;
    private readonly IRelationRepository _relationRepository;
    private readonly IPriceService _priceService;
    private readonly IInventoryService _inventoryService;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IMarketService _marketService;
    private readonly ILanguageBranchRepository _languageBranchRepository;
    private readonly IPublishedStateAssessor _publishedStateAssessor;
    private readonly ILogger<SampleCatalogSeeder> _logger;

    private string _defaultWarehouseCode = DefaultWarehouseCode;

    public SampleCatalogSeeder(
        IContentRepository contentRepository,
        ReferenceConverter referenceConverter,
        IRelationRepository relationRepository,
        IPriceService priceService,
        IInventoryService inventoryService,
        IWarehouseRepository warehouseRepository,
        IMarketService marketService,
        ILanguageBranchRepository languageBranchRepository,
        IPublishedStateAssessor publishedStateAssessor,
        ILogger<SampleCatalogSeeder> logger)
    {
        _publishedStateAssessor = publishedStateAssessor;
        _contentRepository = contentRepository;
        _referenceConverter = referenceConverter;
        _relationRepository = relationRepository;
        _priceService = priceService;
        _inventoryService = inventoryService;
        _warehouseRepository = warehouseRepository;
        _marketService = marketService;
        _languageBranchRepository = languageBranchRepository;
        _logger = logger;
    }

    public void Seed()
    {
        EnsureLanguage(English);
        EnsureLanguage(Swedish);
        EnsureSwedenMarket();
        _defaultWarehouseCode = EnsureDefaultWarehouse();
        EnsureWarehouse(StockholmWarehouseCode, "Stockholm store", isPrimary: false, isPickupLocation: true, "Stockholm", "SWE");

        var catalog = GetOrCreateCatalog();

        var clothing = GetOrCreateNode(catalog, "clothing",
            new("Clothing", "Kläder"),
            new("<p>Shirts and shoes for every day.</p>", "<p>Skjortor och skor för vardagen.</p>"));
        var shirts = GetOrCreateNode(clothing, "shirts",
            new("Shirts", "Skjortor"),
            new("<p>Cotton and linen shirts.</p>", "<p>Skjortor i bomull och linne.</p>"));
        var shoes = GetOrCreateNode(clothing, "shoes",
            new("Shoes", "Skor"),
            new("<p>Shoes for town and trail.</p>", "<p>Skor för stad och stig.</p>"));
        var outdoor = GetOrCreateNode(catalog, "outdoor",
            new("Outdoor", "Friluftsliv"),
            new("<p>Gear for a night under the sky.</p>", "<p>Utrustning för en natt under bar himmel.</p>"));
        var camping = GetOrCreateNode(outdoor, "camping",
            new("Camping", "Camping"),
            new("<p>Tents and camp kitchen.</p>", "<p>Tält och lägerkök.</p>"));

        // Products with variants in several colors and sizes.
        var oxford = GetOrCreateProduct(shirts, "P-OXFORD", new("Oxford shirt", "Oxfordskjorta"), "Northwind",
            new("<p>A classic button-down shirt in soft oxford cotton.</p>",
                "<p>En klassisk button-down-skjorta i mjuk oxfordbomull.</p>"));
        GetOrCreateVariants(oxford, shirts,
            new("OXFORD-WHITE-M", new("Oxford shirt, white, M", "Oxfordskjorta, vit, M"), new("White", "Vit"), "M", 49m, 499m, 25, 5),
            new("OXFORD-WHITE-L", new("Oxford shirt, white, L", "Oxfordskjorta, vit, L"), new("White", "Vit"), "L", 49m, 499m, 12),
            new("OXFORD-BLUE-M", new("Oxford shirt, blue, M", "Oxfordskjorta, blå, M"), new("Blue", "Blå"), "M", 49m, 499m, 8, 3),
            // Out of stock everywhere.
            new("OXFORD-BLUE-L", new("Oxford shirt, blue, L", "Oxfordskjorta, blå, L"), new("Blue", "Blå"), "L", 49m, 499m, 0));

        var linen = GetOrCreateProduct(shirts, "P-LINEN", new("Linen shirt", "Linneskjorta"), "Northwind",
            new("<p>A light linen shirt for warm days.</p>", "<p>En lätt linneskjorta för varma dagar.</p>"));
        GetOrCreateVariants(linen, shirts,
            new("LINEN-SAND-M", new("Linen shirt, sand, M", "Linneskjorta, sand, M"), new("Sand", "Sand"), "M", 59m, 599m, 15, 6),
            new("LINEN-SAND-L", new("Linen shirt, sand, L", "Linneskjorta, sand, L"), new("Sand", "Sand"), "L", 59m, 599m, 9));

        var sneaker = GetOrCreateProduct(shoes, "P-SNEAKER", new("Leather sneaker", "Lädersneaker"), "Fjällstig",
            new("<p>A minimal sneaker in full-grain leather.</p>", "<p>En stilren sneaker i narvläder.</p>"));
        GetOrCreateVariants(sneaker, shoes,
            new("SNEAKER-WHITE-42", new("Leather sneaker, white, 42", "Lädersneaker, vit, 42"), new("White", "Vit"), "42", 119m, 1199m, 6, 2),
            new("SNEAKER-WHITE-44", new("Leather sneaker, white, 44", "Lädersneaker, vit, 44"), new("White", "Vit"), "44", 119m, 1199m, 4),
            new("SNEAKER-BLACK-42", new("Leather sneaker, black, 42", "Lädersneaker, svart, 42"), new("Black", "Svart"), "42", 119m, 1199m, 7, 1));
        // In Outdoor too, as a second category next to its home in Shoes.
        LinkToNode(sneaker, outdoor);

        var tent = GetOrCreateProduct(camping, "P-TENT", new("Trail tent", "Vandringstält"), "Fjällstig",
            new("<p>A light tunnel tent that pitches in minutes.</p>", "<p>Ett lätt tunneltält som slås upp på några minuter.</p>"));
        GetOrCreateVariants(tent, camping,
            new("TENT-2P", new("Trail tent, 2 people", "Vandringstält, 2 personer"), new("Green", "Grön"), "2P", 299m, 2990m, 5, 2),
            new("TENT-3P", new("Trail tent, 3 people", "Vandringstält, 3 personer"), new("Green", "Grön"), "3P", 349m, 3490m, 3));

        // A variant without a product, which is cheaper from four items.
        GetOrCreateVariant(camping,
            new("MUG-ENAMEL", new("Enamel mug", "Emaljmugg"), new("Green", "Grön"), "0.4 l", 12m, 129m, 100, 40),
            volumePrice: new VolumePrice(4, 10m, 99m));

        // A bundle: entries sold together, each keeping its own price and stock.
        var bundle = GetOrCreateBundle(camping, "B-WEEKEND", new("Weekend camping bundle", "Campingpaket för helgen"),
            new("<p>A tent and two mugs for a night out.</p>", "<p>Ett tält och två muggar för en natt ute.</p>"));
        _relationRepository.UpdateRelations(new[]
        {
            EntryRelation<BundleEntry>(bundle, "TENT-2P", 1, 10),
            EntryRelation<BundleEntry>(bundle, "MUG-ENAMEL", 2, 20)
        });

        // A package: entries sold as one item, with a price and stock of its own.
        var package = GetOrCreatePackage(clothing, "PKG-STARTER", new("Starter outfit", "Startoutfit"),
            new("<p>An oxford shirt and leather sneakers at a package price.</p>",
                "<p>En oxfordskjorta och lädersneakers till paketpris.</p>"),
            129m, 1290m, 10);
        _relationRepository.UpdateRelations(new[]
        {
            EntryRelation<PackageEntry>(package, "OXFORD-WHITE-M", 1, 10),
            EntryRelation<PackageEntry>(package, "SNEAKER-WHITE-42", 1, 20)
        });

        _logger.LogInformation("The sample catalog is in place.");
    }

    private void EnsureLanguage(CultureInfo culture)
    {
        var branch = _languageBranchRepository.Load(culture);
        if (branch == null)
        {
            _languageBranchRepository.Save(new LanguageBranch(culture) { Enabled = true });
        }
        else if (!branch.Enabled)
        {
            _languageBranchRepository.Enable(culture);
        }
    }

    private void EnsureSwedenMarket()
    {
        if (_marketService.GetAllMarkets().Any(m => m.MarketId == SwedenMarketId))
        {
            return;
        }

        var market = new MarketImpl(SwedenMarketId)
        {
            MarketName = "Sweden",
            MarketDescription = "Prices in SEK for the sample catalog.",
            IsEnabled = true,
            DefaultCurrency = Sek,
            DefaultLanguage = Swedish
        };
        market.CurrenciesCollection.Add(Sek);
        market.LanguagesCollection.Add(Swedish);
        market.LanguagesCollection.Add(English);
        market.CountriesCollection.Add("SWE");
        _marketService.CreateMarket(market);
    }

    private string EnsureDefaultWarehouse()
    {
        var existing = _warehouseRepository.GetDefaultWarehouse();
        return existing != null
            ? existing.Code
            : EnsureWarehouse(DefaultWarehouseCode, "Default warehouse", isPrimary: true, isPickupLocation: false, "New York", "USA");
    }

    private string EnsureWarehouse(string code, string name, bool isPrimary, bool isPickupLocation, string city, string countryCode)
    {
        if (_warehouseRepository.Get(code) != null)
        {
            return code;
        }

        var now = DateTime.UtcNow;
        _warehouseRepository.Save(new Warehouse
        {
            Code = code,
            Name = name,
            IsActive = true,
            IsPrimary = isPrimary,
            IsFulfillmentCenter = true,
            IsPickupLocation = isPickupLocation,
            IsDeliveryLocation = true,
            Created = now,
            Modified = now,
            CreatorId = nameof(SampleCatalogSeeder),
            ModifierId = nameof(SampleCatalogSeeder),
            ContactInformation = new WarehouseContactInformation { City = city, CountryCode = countryCode }
        });
        return code;
    }

    private ContentReference GetOrCreateCatalog()
    {
        var root = _referenceConverter.GetRootLink();
        var existing = _contentRepository.GetChildren<CatalogContent>(root).FirstOrDefault(c => c.Name == CatalogName);
        if (existing != null)
        {
            return existing.ContentLink.ToReferenceWithoutVersion();
        }

        var catalog = _contentRepository.GetDefault<CatalogContent>(root, English);
        catalog.Name = CatalogName;
        catalog.DefaultCurrency = Usd.CurrencyCode;
        catalog.DefaultLanguage = English.Name;
        catalog.CatalogLanguages = new ItemCollection<string>(new[] { English.Name, Swedish.Name });
        catalog.WeightBase = "kgs";
        catalog.LengthBase = "cm";
        return Publish(catalog);
    }

    private ContentReference GetOrCreateNode(ContentReference parentLink, string code, Text name, Text teaser)
    {
        var existing = _referenceConverter.GetContentLink(code, CatalogContentType.CatalogNode);
        return EnsureTranslated<SampleNode>(existing, parentLink,
            node =>
            {
                node.Code = code;
                node.Name = name.English;
                node.DisplayName = name.English;
                node.Teaser = new XhtmlString(teaser.English);
            },
            node =>
            {
                node.DisplayName = name.Swedish;
                node.Teaser = new XhtmlString(teaser.Swedish);
            });
    }

    private ContentReference GetOrCreateProduct(ContentReference nodeLink, string code, Text name, string brand, Text description)
    {
        return GetOrCreateEntry<SampleProduct>(nodeLink, code, name,
            product =>
            {
                product.Brand = brand;
                product.Description = new XhtmlString(description.English);
            },
            product => product.Description = new XhtmlString(description.Swedish),
            out _);
    }

    private void GetOrCreateVariants(ContentReference productLink, ContentReference nodeLink, params VariantSpec[] variants)
    {
        var relations = variants
            .Select((variant, index) => (Relation)new ProductVariation
            {
                Parent = productLink,
                Child = GetOrCreateVariant(nodeLink, variant),
                SortOrder = (index + 1) * 10
            })
            .ToList();
        _relationRepository.UpdateRelations(relations);
    }

    private ContentReference GetOrCreateVariant(ContentReference nodeLink, VariantSpec spec, VolumePrice volumePrice = null)
    {
        var link = GetOrCreateEntry<SampleVariant>(nodeLink, spec.Code, spec.Name,
            variant =>
            {
                variant.Color = spec.Color.English;
                variant.Size = spec.Size;
            },
            variant => variant.Color = spec.Color.Swedish,
            out var created);

        if (created)
        {
            SetPrices(spec.Code, spec.PriceUsd, spec.PriceSek, volumePrice);
            SetStock(spec.Code, spec.Stock, spec.StockholmStock);
        }

        return link;
    }

    private ContentReference GetOrCreateBundle(ContentReference nodeLink, string code, Text name, Text description)
    {
        return GetOrCreateEntry<SampleBundle>(nodeLink, code, name,
            bundle => bundle.Description = new XhtmlString(description.English),
            bundle => bundle.Description = new XhtmlString(description.Swedish),
            out _);
    }

    private ContentReference GetOrCreatePackage(ContentReference nodeLink, string code, Text name, Text description,
        decimal priceUsd, decimal priceSek, int stock)
    {
        var link = GetOrCreateEntry<SamplePackage>(nodeLink, code, name,
            package => package.Description = new XhtmlString(description.English),
            package => package.Description = new XhtmlString(description.Swedish),
            out var created);

        if (created)
        {
            SetPrices(code, priceUsd, priceSek, volumePrice: null);
            SetStock(code, stock, stockholmStock: 0);
        }

        return link;
    }

    private ContentReference GetOrCreateEntry<T>(ContentReference nodeLink, string code, Text name,
        Action<T> setEnglish, Action<T> setSwedish, out bool created)
        where T : EntryContentBase
    {
        var existing = _referenceConverter.GetContentLink(code, CatalogContentType.CatalogEntry);
        created = ContentReference.IsNullOrEmpty(existing);
        return EnsureTranslated<T>(existing, nodeLink,
            entry =>
            {
                entry.Code = code;
                entry.Name = name.English;
                entry.DisplayName = name.English;
                setEnglish(entry);
            },
            entry =>
            {
                entry.DisplayName = name.Swedish;
                setSwedish(entry);
            });
    }

    // Creates and publishes the content in English unless it exists, then its Swedish translation
    // unless that is published, so an earlier run that stopped half way is completed.
    private ContentReference EnsureTranslated<T>(ContentReference existingLink, ContentReference parentLink,
        Action<T> setEnglish, Action<T> setSwedish)
        where T : CatalogContentBase
    {
        var link = existingLink;
        if (ContentReference.IsNullOrEmpty(link))
        {
            var content = _contentRepository.GetDefault<T>(parentLink, English);
            setEnglish(content);
            link = Publish(content);
        }

        // Catalog content lists every language of its catalog in ExistingLanguages, translated or
        // not, and loads in any of them, so what tells whether the translation is done is whether
        // the Swedish version is published.
        var swedish = _contentRepository.Get<T>(link, Swedish);
        if (!_publishedStateAssessor.IsPublished(swedish, PublishedStateCondition.None))
        {
            var master = _contentRepository.Get<T>(link, English);
            // A draft left by an earlier run is published as it is; otherwise a branch is created.
            var translation = swedish.Status == VersionStatus.CheckedOut
                ? (T)swedish.CreateWritableClone()
                : _contentRepository.CreateLanguageBranch<T>(link, Swedish);
            // The name is shared by all languages and required on each; DisplayName is the translated one.
            translation.Name = master.Name;
            setSwedish(translation);
            Publish(translation);
        }

        return link;
    }

    private ContentReference Publish(IContent content)
    {
        // The seeder runs without a signed-in user, so access checks are skipped.
        return _contentRepository.Save(content, SaveAction.Publish, AccessLevel.NoAccess).ToReferenceWithoutVersion();
    }

    private void LinkToNode(ContentReference entryLink, ContentReference nodeLink)
    {
        _relationRepository.UpdateRelation(new NodeEntryRelation
        {
            Parent = nodeLink,
            Child = entryLink,
            IsPrimary = false,
            SortOrder = 100
        });
    }

    private T EntryRelation<T>(ContentReference parentLink, string childCode, decimal quantity, int sortOrder)
        where T : EntryRelation, new()
    {
        return new T
        {
            Parent = parentLink,
            Child = _referenceConverter.GetContentLink(childCode, CatalogContentType.CatalogEntry),
            Quantity = quantity,
            SortOrder = sortOrder
        };
    }

    private void SetPrices(string code, decimal priceUsd, decimal priceSek, VolumePrice volumePrice)
    {
        var key = new CatalogKey(code);
        var prices = new List<IPriceValue>
        {
            Price(key, MarketId.Default, new Money(priceUsd, Usd), 0),
            Price(key, SwedenMarketId, new Money(priceSek, Sek), 0)
        };
        if (volumePrice != null)
        {
            prices.Add(Price(key, MarketId.Default, new Money(volumePrice.PriceUsd, Usd), volumePrice.MinQuantity));
            prices.Add(Price(key, SwedenMarketId, new Money(volumePrice.PriceSek, Sek), volumePrice.MinQuantity));
        }

        _priceService.SetCatalogEntryPrices(key, prices);
    }

    private static PriceValue Price(CatalogKey key, MarketId marketId, Money unitPrice, decimal minQuantity)
    {
        return new PriceValue
        {
            CatalogKey = key,
            MarketId = marketId,
            CustomerPricing = CustomerPricing.AllCustomers,
            ValidFrom = AvailableFrom,
            MinQuantity = minQuantity,
            UnitPrice = unitPrice
        };
    }

    private void SetStock(string code, int stock, int stockholmStock)
    {
        var records = new List<InventoryRecord> { Stock(code, _defaultWarehouseCode, stock) };
        if (stockholmStock > 0)
        {
            records.Add(Stock(code, StockholmWarehouseCode, stockholmStock));
        }

        _inventoryService.Save(records);
    }

    private static InventoryRecord Stock(string code, string warehouseCode, int quantity)
    {
        return new InventoryRecord
        {
            CatalogEntryCode = code,
            WarehouseCode = warehouseCode,
            IsTracked = true,
            PurchaseAvailableQuantity = quantity,
            PurchaseAvailableUtc = AvailableFrom,
            PreorderAvailableUtc = AvailableFrom,
            BackorderAvailableUtc = AvailableFrom
        };
    }

    private sealed record Text(string English, string Swedish);

    private sealed record VariantSpec(
        string Code, Text Name, Text Color, string Size, decimal PriceUsd, decimal PriceSek, int Stock, int StockholmStock = 0);

    private sealed record VolumePrice(decimal MinQuantity, decimal PriceUsd, decimal PriceSek);
}
