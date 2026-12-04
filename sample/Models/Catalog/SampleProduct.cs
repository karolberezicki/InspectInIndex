using System.ComponentModel.DataAnnotations;
using EPiServer.Commerce.Catalog.ContentTypes;
using EPiServer.Commerce.Catalog.DataAnnotations;

namespace InspectInIndex.Sample.Models.Catalog;

/// <summary>
/// A product that groups variants, such as a shirt sold in several colors and sizes.
/// </summary>
[CatalogContentType(
    GUID = "bfc7bd15-5a7f-454e-b9a9-c69a80805346",
    MetaClassName = "SampleProduct",
    DisplayName = "Sample product",
    Description = "A product that groups variants.")]
public class SampleProduct : ProductContent
{
    [Display(Name = "Brand", Order = 10)]
    public virtual string Brand { get; set; }

    [CultureSpecific]
    [Display(Name = "Description", Order = 20)]
    public virtual XhtmlString Description { get; set; }
}
