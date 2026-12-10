# Vela

## Never hand-write SpacetimeDB bindings

`src/Vela/Bindings/` is generated code. Don't edit, add or patch files there by hand, even to match
a schema change. Regenerate the whole directory from the live module's schema with
`scripts/regenerate-bindings.sh`, as described in `README.md` ("Regenerating the SpacetimeDB
bindings"), and fix any mapping code it breaks in the same commit.
