using System.ComponentModel.DataAnnotations;
using EPiServer.Commerce.Catalog.ContentTypes;
using EPiServer.Commerce.Catalog.DataAnnotations;

namespace InspectInIndex.Sample.Models.Catalog;

/// <summary>
/// A package: entries sold as one item, with a price and stock of its own.
/// </summary>
[CatalogContentType(
    GUID = "29980492-e9c4-4515-ae46-96b2c293d419",
    MetaClassName = "SamplePackage",
    DisplayName = "Sample package",
    Description = "Entries sold as one item, with a price and stock of its own.")]
public class SamplePackage : PackageContent
{
    [CultureSpecific]
    [Display(Name = "Description", Order = 10)]
    public virtual XhtmlString Description { get; set; }
}
