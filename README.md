# Bike Parts Compatibility Ledger

Compare part and frame interface tags in a catalog and report missing or conflicting adapters.

![Excerpt of the sample command output](docs/demo.webp)

## Run

Install the .NET 8 SDK and run these commands from the repository root.

```sh
dotnet build --nologo -c Release
dotnet bin/Release/net8.0/App.dll sample.json
```

## Compare interfaces

List a connection's label, interface family (**kind**), **frameTag**,
and **partTag**. List each adapter in the catalog under its own **id**
and **kind** with explicit **fromFrameTag** and **toPartTag**. Tags and
interface families use exact case-sensitive strings. Equal tags match
directly. A catalog adapter must point in the stated direction and
belong to the same family. The ledger shows reversed catalog entries
for inspection and lists all candidates when a connection has more than one.

The bundled catalog uses invented labels. This is an inventory check
that evaluates declared interface tags. It makes no inference about
dimensions, loads, clearances, or manufacturer compatibility.

## Verify

After building, run `python check.py` with Python 3.11 or newer.
The checks cover the sample, edge cases, and invalid inputs.

## Report field `reverseOnlyConnections`

Connections with only reverse-direction adapters in the catalog, in request order.

Every JSON object must have unique field names, including nested records.
