# Hashtag

## Overview
Hashtag is a Windows Forms notebook whiteboarding application built with .NET 8.0. It provides a library-centric workflow for organising notebooks, managing double-page spreads, and editing rich canvas boards that support text, shapes, images, and snapshots. The application persists content locally using LiteDB and produces thumbnails and export packages to simplify sharing and archival.

## Architecture and Design Notes
- **Layered project structure** – The solution separates responsibilities into `Domain`, `Data`, `UI`, and `Utils` namespaces to isolate models, persistence, presentation, and infrastructure helpers respectively.【F:src/Hashtag/Domain/Notebook.cs†L8-L65】【F:src/Hashtag/Data/PageRepository.cs†L1-L34】  Static `AppServices` wires repositories and utilities together lazily so Windows Forms screens can request dependencies without manual wiring.【F:src/Hashtag/Utils/AppServices.cs†L6-L36】
- **Local-first data strategy** – `LiteDbContext` stores LiteDB files plus binary assets under the executable directory (`data/` and `vault/`).  All repositories share that context to ensure consistent file layout and enable XCOPY deployment scenarios.【F:src/Hashtag/Data/LiteDbContext.cs†L9-L49】  Asset, snapshot, and thumbnail helpers generate deterministic file names anchored in that vault.【F:src/Hashtag/Utils/PathService.cs†L15-L33】
- **UX principles** – Each workflow favours direct-manipulation controls paired with explicit confirmation steps: toolbar buttons across library, notebook, and board views surface common actions, while modal prompts confirm destructive or contextual operations such as renaming notebooks, deleting notebooks, naming text blocks, snapshots, and exports.【F:src/Hashtag/UI/Forms/LibraryForm.cs†L14-L229】【F:src/Hashtag/UI/Forms/BoardForm.cs†L23-L166】
- **Content portability** – Import/export flows wrap notebooks as JSON plus binary assets in ZIP archives.  During import assets are remapped into the local vault and identifiers are regenerated to avoid collisions.【F:src/Hashtag/Utils/ZipService.cs†L19-L105】  Pages saved through the board form also regenerate notebook thumbnails for a consistent library view.【F:src/Hashtag/UI/Forms/BoardForm.cs†L78-L122】
- **Dependencies** – The project targets `net8.0-windows`, enables Windows Forms, and uses `LiteDB` 5.0 for the embedded document database. GDI+ (`System.Drawing`) powers thumbnail rendering and board exports.【F:src/Hashtag/Hashtag.csproj†L1-L19】【F:src/Hashtag/Utils/ThumbnailService.cs†L1-L43】

## Environment Setup
1. **Install .NET 8 SDK** – Download the SDK from [https://dotnet.microsoft.com/download](https://dotnet.microsoft.com/download) and ensure `dotnet --version` reports 8.0 or later.
2. **Windows desktop prerequisites** – Because the app uses Windows Forms, development and execution must occur on Windows 10/11 with .NET Desktop Runtime components installed. Visual Studio 2022 (17.8+) or JetBrains Rider are optional but provide designer and debugging support.
3. **Clone the repository** – `git clone https://.../Hashtag.git && cd Hashtag` (replace with your remote).

## Build and Run
```bash
# Restore dependencies
 dotnet restore Hashtag.sln

# Build the solution (Debug configuration by default)
 dotnet build Hashtag.sln

# Launch the Windows Forms application
 dotnet run --project src/Hashtag/Hashtag.csproj
```
Run commands from an elevated Developer Command Prompt or PowerShell on Windows to ensure the Windows Forms runtime is available.

## Publish (win-x64 single-file)
The project file already configures Release builds for a self-contained, single-file `win-x64` deployment.【F:src/Hashtag/Hashtag.csproj†L10-L15】  To produce publishable artefacts:

```bash
# Publish a release build for Windows 64-bit as a single file
 dotnet publish src/Hashtag/Hashtag.csproj \
   -c Release \
   -r win-x64 \
   --self-contained true \
   /p:PublishSingleFile=true
```
The output resides in `src/Hashtag/bin/Release/net8.0-windows/win-x64/publish/` and contains `Hashtag.exe`, the embedded LiteDB runtime, and required native assets.  You can copy the entire folder to a Windows machine and run `Hashtag.exe`; user data is created under `data/` and `vault/` within that directory on first launch.【F:src/Hashtag/Data/LiteDbContext.cs†L15-L36】

## Usage Guide
### Library workflow
1. Launch the application to open the **Notebook Library** view.  Existing notebooks are rendered as cards inside a scrollable panel.【F:src/Hashtag/UI/Forms/LibraryForm.cs†L16-L67】
2. Use **New Notebook** to create a fresh notebook pre-populated with a cover page; the notebook and first page are inserted into LiteDB and persisted automatically.【F:src/Hashtag/UI/Forms/LibraryForm.cs†L69-L99】
3. Select **Import ZIP** to load a notebook archive.  Assets are copied into the local vault, identifiers are regenerated, and the new notebook opens immediately.【F:src/Hashtag/UI/Forms/LibraryForm.cs†L101-L124】【F:src/Hashtag/Utils/ZipService.cs†L59-L105】
4. Use the inline **Rename** and **Delete** buttons on each notebook card—or right-click for the same context menu—to manage notebooks.  Rename updates the notebook title immediately through the notebook service, while delete requests confirmation before removing the notebook and all of its pages.【F:src/Hashtag/UI/Controls/NotebookCard.cs†L15-L118】【F:src/Hashtag/UI/Forms/LibraryForm.cs†L126-L229】
5. Click a notebook card to open it in the notebook view.

### Notebook workflow
1. The notebook view lists pages using a double-page control for quick navigation.【F:src/Hashtag/UI/Forms/NotebookForm.cs†L21-L54】
2. **Add Page** appends a new page with sequential indexing, persists it, and rebinds the control before automatically opening the page in the board editor.【F:src/Hashtag/UI/Forms/NotebookForm.cs†L56-L89】
3. **Export ZIP** serialises the notebook plus all pages into an interchange archive for sharing or backup.【F:src/Hashtag/UI/Forms/NotebookForm.cs†L91-L112】【F:src/Hashtag/Utils/ZipService.cs†L33-L58】
4. Double-click (or otherwise select) a page to edit it on the board canvas.

### Board workflow
1. The board editor loads the selected page’s canvas document and synchronises the snap-to-grid setting with the toolbar checkbox.【F:src/Hashtag/UI/Forms/BoardForm.cs†L23-L77】【F:src/Hashtag/UI/Forms/BoardForm.cs†L129-L141】
2. Use toolbar actions to add text, shapes, or images.  Image imports prompt for a source file, copy the asset into the vault, and add it to the canvas with a sensible default size.【F:src/Hashtag/UI/Forms/BoardForm.cs†L99-L158】
3. **Save** persists canvas changes, regenerates a thumbnail image, and updates notebook timestamps so the library reflects recent activity.【F:src/Hashtag/UI/Forms/BoardForm.cs†L78-L122】
4. **Snapshot** serialises the current canvas to a JSON file for versioning, while **Export PNG** renders the canvas to an image file for external sharing.【F:src/Hashtag/UI/Forms/BoardForm.cs†L142-L194】【F:src/Hashtag/Utils/SnapshotService.cs†L17-L52】

## Data Storage and Assets
- LiteDB collections (`notebooks`, `pages`) live in `data/hashtag.db` alongside the deployed executable.【F:src/Hashtag/Data/LiteDbContext.cs†L19-L31】
- Binary artefacts (cover images, page thumbnails, imported assets, snapshots) are stored under `vault/` with generated names so references remain valid even when archives are exchanged between machines.【F:src/Hashtag/Utils/PathService.cs†L15-L33】【F:src/Hashtag/Utils/ThumbnailService.cs†L11-L42】
- ZIP exports include JSON snapshots of notebooks and pages plus copied assets to support fully offline sharing.【F:src/Hashtag/Utils/ZipService.cs†L19-L105】

## Maintenance Tips for Future Contributors
- Repositories currently rely on LiteDB indexes for notebook name and page notebook ID queries; keep indexes aligned with any new query patterns.【F:src/Hashtag/Data/NotebookRepository.cs†L13-L35】【F:src/Hashtag/Data/PageRepository.cs†L13-L34】
- `AppServices` is intentionally static to reduce Windows Forms boilerplate.  If you introduce long-running background tasks, ensure resources are disposed or migrate to dependency injection.
- Canvas rendering and thumbnail generation use `System.Drawing`; if cross-platform support becomes a goal, plan to replace these components with a cross-platform drawing library.
- The publish profile assumes single-file distribution.  If you add native dependencies, verify they are included via `IncludeNativeLibrariesForSelfExtract` or adjust packaging accordingly.【F:src/Hashtag/Hashtag.csproj†L10-L15】

## Self-review Checklist
- [x] Documented environment setup, build steps, win-x64 single-file publish flow, and detailed usage guidance across library, notebook, and board workflows in this README.
- [x] Captured major design decisions, UX principles, data storage strategy, and dependency notes to assist maintainers.
- [x] Verified this README now contains a self-review checklist covering every acceptance criterion.
