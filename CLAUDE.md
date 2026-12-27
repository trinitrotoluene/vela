# Vela

## Never hand-write SpacetimeDB bindings

`src/Vela/Bindings/` is generated code. Don't edit, add or patch files there by hand, even to match
a schema change. Regenerate the whole directory from the live module's schema with
`scripts/regenerate-bindings.sh`, as described in `README.md` ("Regenerating the SpacetimeDB
bindings"), and fix any mapping code it breaks in the same commit.

## Data that goes only to ConvergeDB

Convert it straight from the game's row to its contract (`Vela.Contracts`), in one function in
`ConvergeDbConverters`, and keep ids as numbers. Register the table in `EventSubscriberService` with
`RegisterStateTable` (one entity per row) or `RegisterEventTable` (one event per row), and add the
kind at the end of `RegisterAllKindsAsync`: without it the gateway stops when it registers the
table. Also add the table's query to `BuildSubscriptionQueries` in `EventGatewayService`: without it
no rows arrive, and nothing reports that. Its writes are counted under the kind's name
(`CraftStepEvent`), where older tables use the record's name (`BitcraftMarketTradeEvent`).

Don't add a `Bitcraft*` record and mapper for it. Those are for static data written to Postgres,
where the record is the table, and for the existing tables until they are moved. They turn ids into
text, as the Redis messages they were made for did, only for the converter to parse them back: that
allocates for every row, and a field added has to go through record, mapper and converter. Readers
are shielded from changes of the game's schema by the contract and its converter, and those stay.
