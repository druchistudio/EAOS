# Backend restore and complete solution build
dotnet restore EAOS.sln
dotnet build EAOS.sln --configuration Release --no-restore

# Backend test suites
dotnet test EAOS.sln --configuration Release --no-build --no-restore

# Frontend workspace
pnpm install
pnpm -r build
pnpm -r test