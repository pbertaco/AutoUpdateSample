# AutoUpdateSample (sem bibliotecas externas)

Este exemplo cria dois projetos .NET 8 minimalistas:
- `App`: aplicativo console que verifica a última versão no GitHub Releases e dispara o updater.
- `Updater`: utilitário que aplica o update (extrai o ZIP e substitui arquivos), depois relança o app.

Observação: WinForms/WPF não são necessários para testar o fluxo. Funciona em Windows e pode ser compilado no macOS; executar o updater e substituir binários do app em uso é mais confiável em Windows.

## Estrutura
```
AutoUpdateSample/
  App/
    App.csproj
    Program.cs
  Updater/
    Updater.csproj
    Program.cs
  README.md
```

## Como testar
1. Instale .NET 8 SDK.
2. Ajuste `owner` e `repo` em `App/Program.cs` para apontar ao seu repositório que tem Releases com um asset `.zip` do app.
3. Compile ambos:

```zsh
cd AutoUpdateSample/Updater
dotnet build -c Release
cd ../App
mkdir -p Updater
cp ../Updater/bin/Release/net8.0/Updater* ./Updater/
dotnet run
```

O app irá:
- Ler `https://api.github.com/repos/<owner>/<repo>/releases/latest`.
- Comparar a `tag_name` com a versão embutida do app (`1.0.0`).
- Baixar o ZIP do asset do release mais recente, se for maior.
- Executar o `Updater` com os argumentos necessários; o updater aguarda o app finalizar, extrai o ZIP para uma pasta temporária e copia os arquivos para o diretório do app, então relança.

## Publicando um Release
- Gere o ZIP com seus binários:
```zsh
dotnet publish -c Release -r win-x64 --self-contained false
zip -r MyApp-1.0.1.zip ./bin/Release/net8.0-windows/win-x64/publish
```
- Crie um Release `v1.0.1` no GitHub e anexe `MyApp-1.0.1.zip`.

## Segurança e integridade
- Publique um arquivo `.sha256` junto do ZIP; valide o checksum no `App` antes de acionar o updater.
- Assine binários (Authenticode em Windows).
- Use token do GitHub (`PAT`) para aumentar o rate limit se necessário.

## Observações
- Em macOS/Linux, a substituição de arquivos em uso pode variar; encerre o processo antes da cópia (o updater já aguarda). Em alguns cenários, permissões de execução podem exigir `chmod +x` após extração.
- Para canais beta vs estável, em vez de `latest`, liste releases e filtre por `prerelease`.
