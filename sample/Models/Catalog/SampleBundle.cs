using System.ComponentModel.DataAnnotations;
using EPiServer.Commerce.Catalog.ContentTypes;
using EPiServer.Commerce.Catalog.DataAnnotations;

namespace InspectInIndex.Sample.Models.Catalog;

/// <summary>
/// A bundle: entries sold together, each priced and stocked on its own.
/// </summary>
[CatalogContentType(
    GUID = "6b052351-932f-4cae-b7f9-062a56ad62e6",
    MetaClassName = "SampleBundle",
    DisplayName = "Sample bundle",
    Description = "Entries sold together, each priced and stocked on its own.")]
public class SampleBundle : BundleContent
{
    [CultureSpecific]
    [Display(Name = "Description", Order = 10)]
    public virtual XhtmlString Description { get; set; }
}
