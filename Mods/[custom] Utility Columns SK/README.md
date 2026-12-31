# Utility Columns SK for RimWorld 1.7

NEPH and Maxim created Utility Columns. Pacas adapted its definitions and assets for Hardcore SK. This port retains the seven SK buildings and their definition names.

- [Pacas HSK adaptation](https://github.com/pacas/Pacas-HSK-Patches/tree/master/Utility%20Columns)
- [Utility Columns C# source](https://github.com/RealTelefonmast/UtilityColumns)
- [GNU GPL v3](LICENSE)

The port updates the compiled code for the RimWorld 1.7 API and puts the buildings in Hardcore SK's existing Columns subcategory. Build the bundled source with the .NET 10 SDK.

```sh
dotnet build Source/RimWorldColumns.csproj -c Release
```
