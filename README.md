# Krlbr.InspectInIndex #
A quick and easy way to inspect Optimizely content in the Optimizely Search and Navigation index, without having to use the Optimizely Search and Navigation Explore view.

When installed, you may select a new view called Inspect In Index. This will show the current content's raw form in the Search and Navigation (Find) index, with the options to index, re-index or delete content from the index.

![](doc/img/iii.png)

## Attribution ##
This package is a fork of [EPiCode.InspectInIndex](https://github.com/BVNetwork/InspectInIndex), originally created by Per Magne Skuseth and Haakon Peder Haugsten at BV Network AS, and is distributed under the same MIT license. Compared to the original, this fork communicates with the backend through a regular API controller using the browser fetch API (with server-side read-after-write verification), and targets .NET 10.

## Compatibility ##
- .NET 10
- Optimizely CMS 12 (CMS core >= 12.24.1, CMS UI >= 12.34.5)
- Optimizely Search & Navigation (EPiServer.Find) 16.2 – 17.x

Note: Search & Navigation 17 requires a full re-index of your site after upgrading, and the indexed documents will contain `$$type`-suffixed property fields, which will be visible in the Inspect In Index view.

If you are migrating from the original EPiCode.InspectInIndex package, uninstall it first — the two packages register the same view.

## Installation ##
Run the following command in the NuGet Package Manager Console for your web site:
```
install-package Krlbr.InspectInIndex
```
You need to add the Optimizely NuGet feed (https://nuget.optimizely.com/v3/index.json) as a package source.

## Configuration ##

Add the Inspect In Index in the Startup.cs in the ConfigureServices method. Below is an example

```
public void ConfigureServices(IServiceCollection services)
{
...

	services.AddInspectInIndex();

...
}
```

By default, only users with the "Administrators", "CmsAdmins" or "WebAdmins" role will have access to the view. You may override this with your own authorization policy:

```
 services.AddInspectInIndex(policy =>
            {
                policy.RequireRole("MyRole");
            });
```
