# Storage Lens

Aplicação desktop para Windows que analisa o armazenamento de pastas e unidades, exibe o uso de espaço de forma detalhada e permite limpeza segura de arquivos e pastas selecionados.

## Requisitos

- Windows 10 ou superior
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (LTS)

## Arquitetura

```
StorageLens.sln
src/
  StorageLens.App/       → Interface WPF (MVVM) e ViewModels
  StorageLens.Core/    → Modelos, regras de negócio e interfaces
  StorageLens.Windows/ → Integrações nativas do Windows (Lixeira, Explorer, DriveInfo)
tests/
  StorageLens.Core.Tests/ → Testes unitários (xUnit)
```

### Camadas

| Projeto | Responsabilidade |
|---------|------------------|
| **StorageLens.Core** | Scanner iterativo, filtros, ordenação, formatação, contratos (`IStorageScanner`, `IDriveInfoService`, `IFileDeletionService`, `IExplorerService`) |
| **StorageLens.Windows** | `IFileOperation` com `FOFX_RECYCLEONDELETE`, `DriveInfo`, Explorador, detecção de reparse points |
| **StorageLens.App** | UI WPF com CommunityToolkit.Mvvm, temas claro/escuro, injeção de dependências |

## Funcionalidades (MVP)

- Seleção e análise recursiva de pastas com progresso em tempo real e cancelamento
- Informações da unidade (total, usado, livre, percentual) via `System.IO.DriveInfo`
- Tabela virtualizada com filtros, ordenação e navegação por pastas
- Exclusão via Lixeira (padrão) ou permanente (com confirmação extra)
- Interface em português do Brasil, temas claro e escuro

## Comandos

### Restaurar e compilar

```bash
dotnet restore
dotnet build
```

### Executar testes

```bash
dotnet test
```

### Executar a aplicação

```bash
dotnet run --project src/StorageLens.App/StorageLens.App.csproj
```

## Uso

1. Clique em **Selecionar pasta** e escolha uma pasta ou unidade.
2. Aguarde a análise (acompanhe o progresso na barra superior).
3. Use filtros e ordenação para encontrar itens grandes ou antigos.
4. Marque os itens desejados com o checkbox.
5. Clique em **Mover para a Lixeira** (recomendado) ou **Excluir permanentemente**.
6. Confirme na janela de diálogo antes da exclusão.

## Observações

- A data de **último acesso** é exibida apenas como referência — o Windows nem sempre a atualiza.
- Junctions, links simbólicos e reparse points **não são seguidos** por padrão.
- Itens sem permissão são ignorados individualmente; a análise continua.
- A aplicação **não requer** execução como administrador.

## Licença

Consulte o arquivo [LICENSE](LICENSE).
