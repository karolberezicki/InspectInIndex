using System.ComponentModel.DataAnnotations;
using EPiServer.Commerce.Catalog.ContentTypes;
using EPiServer.Commerce.Catalog.DataAnnotations;

namespace InspectInIndex.Sample.Models.Catalog;

/// <summary>
/// A sellable item with its own price and stock: a variant of a product, or an item on its own.
/// </summary>
[CatalogContentType(
    GUID = "cfafcf24-3149-4e8f-b92f-8567b2f7e4c2",
    MetaClassName = "SampleVariant",
    DisplayName = "Sample variant",
    Description = "A sellable item with its own price and stock.")]
public class SampleVariant : VariationContent
{
    [CultureSpecific]
    [Display(Name = "Color", Order = 10)]
    public virtual string Color { get; set; }

    [Display(Name = "Size", Order = 20)]
    public virtual string Size { get; set; }
}
