# Model preview renderer

Headless Three.js bundle used by `ModelPreviewGenerationService` (Puppeteer).

```bash
npm install
npm run build
```

Output is written to `../wwwroot/model-preview/`. The API `dotnet build` runs this automatically unless `SkipModelPreviewRendererBuild=true`.