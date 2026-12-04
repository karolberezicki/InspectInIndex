# Inspect In Index sample site

An Optimizely site for trying Krlbr.InspectInIndex while developing it: the Alloy MVC template
with Commerce Connect and Search & Navigation (Find) added, and a sample catalog. It references
the add-on as a project, so it always runs the code in `../src`.

- Optimizely CMS 12 (EPiServer.CMS 12.35) with the Alloy content, in English and Swedish
- Commerce Connect 14 (EPiServer.Commerce 14.49)
- Search & Navigation 17 (EPiServer.Find.Cms 17.1, EPiServer.Find.Commerce 12.3), which needs an
  index on Search Engine 2.0
- .NET 10, because the add-on targets it

## Setup

You need the .NET 10 SDK (`global.json` in the repository root selects it), a SQL Server you can
reach with Windows authentication, and a Search & Navigation index (a free developer index from
https://find.optimizely.com works).

1. Create two empty databases. The CMS and Commerce create their schema on first start.

   ```
   sqlcmd -E -S . -Q "CREATE DATABASE [InspectInIndexSample.Cms]; CREATE DATABASE [InspectInIndexSample.Commerce];"
   ```

2. Store the connection strings and the index in user secrets, never in appsettings:

   ```
   cd sample
   dotnet user-secrets set "ConnectionStrings:EPiServerDB" "Data Source=.;Initial Catalog=InspectInIndexSample.Cms;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
   dotnet user-secrets set "ConnectionStrings:EcfSqlConnection" "Data Source=.;Initial Catalog=InspectInIndexSample.Commerce;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
   dotnet user-secrets set "EPiServer:Find:DefaultIndex" "<index name>"
   dotnet user-secrets set "EPiServer:Find:ServiceUrl" "<private URL of the index>"
   ```

3. Run the site and open https://localhost:5000:

   ```
   dotnet run --project sample
   ```

## What happens on the first start

- The Alloy content is imported from `App_Data/DefaultSiteContent.episerverdata` and the site is set up.
- You are sent to `/Util/Register` to create the first administrator (in the WebAdmins role).
- The sample catalog is created (`Business/Catalog/SampleCatalogSeeder.cs`). It runs on every start but
  only adds what is missing, so edits made in the UI are kept, and an item you delete comes back on
  the next start.

To index everything, run **Search & Navigation Content Indexing Job** under
Settings > Scheduled Jobs. The scheduler is off in Development, but jobs can be started by hand.
Content is also indexed when it is published.

## The sample catalog

**Sample catalog**, in English and Swedish:

| Code | Type | Notes |
|---|---|---|
| clothing, shirts, shoes, outdoor, camping | Category (`SampleNode`) | Two levels |
| P-OXFORD, P-LINEN, P-SNEAKER, P-TENT | Product (`SampleProduct`) | With variants. P-SNEAKER is also in Outdoor, a second category |
| OXFORD-*, LINEN-*, SNEAKER-*, TENT-* | Variant (`SampleVariant`) | Color and size. OXFORD-BLUE-L is out of stock |
| MUG-ENAMEL | Variant | Not part of a product. Cheaper from 4 items |
| B-WEEKEND | Bundle (`SampleBundle`) | A tent and two mugs, each with its own price and stock |
| PKG-STARTER | Package (`SamplePackage`) | A shirt and sneakers, with its own price and stock |

Prices are in USD in the Default market and in SEK in the Sweden market (SE). Stock is in the
default warehouse and in a Stockholm store.

## Working on the add-on

`Startup` serves the add-on's `module.config` and `ClientResources` straight from `../src`, instead
of from the zip the package installs. A change to a script shows after a browser refresh; a
change to C# needs a rebuild and restart.

Open the view on any page, block, media or catalog item: select **Inspect in index** in the view
menu at the top right of the editing area.

### Testing access rights

The default policy lets in Administrators, CmsAdmins and WebAdmins, and the administrator created
at `/Util/Register` is in WebAdmins only. Alloy gives Administrators and WebAdmins full access, and
Everyone read access. To see the view as a user who can read content but not publish it:

1. In Settings > Access Rights, pick a page, stop inheriting and give WebAdmins Read only.
2. Open that page in the Inspect in index view: Index, Reindex and Delete are disabled, with a
   tooltip that says why.
3. Remove Read for both WebAdmins and Everyone: the view says you don't have read access.

## Starting over

Stop the site, then drop and recreate the databases:

```
sqlcmd -E -S . -Q "DROP DATABASE [InspectInIndexSample.Cms]; DROP DATABASE [InspectInIndexSample.Commerce];"
```

Then delete `App_Data/blobs` and `App_Data/SearchIndex`, and clear the index from the Search &
Navigation admin page (find.optimizely.com), so documents from the old databases don't linger.
