using System.ComponentModel.DataAnnotations;
using EPiServer.Commerce.Catalog.ContentTypes;
using EPiServer.Commerce.Catalog.DataAnnotations;

namespace InspectInIndex.Sample.Models.Catalog;

/// <summary>
/// A category in the sample catalog.
/// </summary>
[CatalogContentType(
    GUID = "d3950d9f-d1bb-49e5-9950-7007039c732d",
    MetaClassName = "SampleNode",
    DisplayName = "Sample category",
    Description = "A category in the sample catalog.")]
public class SampleNode : NodeContent
{
    [CultureSpecific]
    [Display(Name = "Teaser", Order = 10)]
    public virtual XhtmlString Teaser { get; set; }
}
