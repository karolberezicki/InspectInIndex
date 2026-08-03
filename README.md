# Inspect In Index #
A quick and easy way to inspect Optimizely content in the Optimizely Search and Navigation index, without having to use the Optimizely Search and Navigation Explore view.

When installed, you may select a new view called Inspect In Index. This will show the current content's raw form in the EPiServer Find Index, with the options to index, re-index or delete content from the index.

![](https://raw.githubusercontent.com/BVNetwork/InspectInIndex/master/doc/img/iii.png)

## Compatibility ##
- Optimizely CMS 12
- Optimizely Search & Navigation (EPiServer.Find) 16.2 – 17.x

Note: Search & Navigation 17 requires a full re-index of your site after upgrading, and the indexed documents will contain `$$type`-suffixed property fields, which will be visible in the Inspect In Index view.

## Installation ##
Run the following command in the NuGet Package Manager Console for your web site:
```
install-package EPiCode.InspectInIndex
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

