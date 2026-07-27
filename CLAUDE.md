# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

Play Economy is a .NET microservices project. Currently the solution (`PlayEconomy.slnx`) contains a single service, `Play.Catalog.Service`, a minimal-API catalog CRUD service backed by MongoDB. It targets **.NET 10** with nullable reference types and implicit usings enabled.

## Commands

Run from the repo root (all target the solution or the single project).

```bash
dotnet build                                   # build the solution
dotnet run --project src/Play.Catalog.Service  # run the service (https://localhost:5001, http://localhost:5000)
dotnet watch --project src/Play.Catalog.Service run  # run with hot reload
```

There is no test project yet. When adding one, `dotnet test` runs the suite and `dotnet test --filter "FullyQualifiedName~<name>"` runs a single test.

### MongoDB

The service requires a MongoDB instance at `mongodb://localhost:27017` (see `appsettings.json` → `MongoDbSettings`). Note that `DatabaseName` is **not** set in config, so `GetDatabase(settings.DatabaseName)` will currently fail at startup until a `DatabaseName` is supplied via config or environment. Spin up Mongo locally, e.g.:

```bash
docker run -d --name mongo -p 27017:27017 mongo
```

### HTTP testing

`src/Play.Catalog.Service/http-client.env.json` defines the `dev` environment (base address `https://localhost:5001`) for `.http` request files.

## Architecture

The service uses **Vertical Slice Architecture** on top of MediatR. Each operation is a self-contained "feature" rather than being split across shared controller/service/DTO layers.

- **`Program.cs`** — Composition root and the entire HTTP surface. Minimal-API endpoints under the `/items` group each do nothing but translate an HTTP request into a MediatR `Command`/`Query`, `Send` it, and map the result to an HTTP status (`Created`, `Ok`, `NoContent`, `NotFound`). Keep endpoints this thin; put behavior in the feature handler.

- **`Features/Items/*.cs`** — One static class per operation (`CreateItem`, `GetItems`, `GetItemById`, `UpdateItem`, `DeleteItem`). Each nests everything that operation needs: the `Command`/`Query` record (implementing `IRequest<T>`), its `Result` record (a per-feature DTO — each feature owns its own shape, they are intentionally not shared), an optional FluentValidation `Validator`, and an `internal sealed Handler`. Add a new operation by adding a new file in this shape and wiring one endpoint in `Program.cs`; MediatR and FluentValidation are both registered by assembly scanning, so handlers and validators are discovered automatically.

- **`Features/ValidationBehavior.cs`** — A MediatR `IPipelineBehavior` registered as an open behavior. It runs all `IValidator<TRequest>` for an incoming request before the handler and throws `ValidationException` on failure. That exception is caught by middleware in `Program.cs` and converted into an RFC 7807 `HttpValidationProblemDetails` (HTTP 400). Validation lives in the pipeline, not in handlers or endpoints.

- **`Repositories/`** — `IRepository<T>` is the generic persistence abstraction (async CRUD keyed by `Guid`). `MongoRepository<T>` is the live implementation and the one wired up in `Program.cs`; `InMemRepository<T>` is an in-memory alternative (its DI registration is commented out in `Program.cs`, useful for swapping in during testing). Both resolve the entity's id via an `Id` property by reflection, so entities must expose a `Guid Id`.

- **`Entities/Item.cs`** — The MongoDB-persisted domain model. `Id` is a `Guid` stored as a BSON string (`[BsonId]` + `[BsonRepresentation(BsonType.String)]`). The Mongo collection name (`"items"`) is hard-coded in `Program.cs` where the repository is registered.

### Request flow

HTTP endpoint (`Program.cs`) → MediatR `Send` → `ValidationBehavior` (runs validators) → feature `Handler` → `IRepository<Item>` → MongoDB. Results flow back as per-feature `Result` records mapped to HTTP responses.

## Conventions

`.editorconfig` enforces (as build warnings): file-scoped namespaces, 4-space indent, K&R brace style (`csharp_new_line_before_open_brace = none`), and `var` for built-in types. `CS8618` (non-nullable field uninitialized) is a warning. Follow the existing feature-slice pattern — nested `Command`/`Query` + `Result` + `Validator` + `Handler` in a single static class per operation — rather than introducing shared service/DTO layers.
