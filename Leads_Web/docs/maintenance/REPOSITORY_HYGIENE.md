# Higiene do repositório e preparação de pacotes

Atualizado em: 2026-06-19.

## O que nunca deve ser removido

- `.git/`, quando o workspace for um clone real;
- migrations, arquivos de deploy e documentação;
- arquivos `*.local.md` privados não devem ser incluídos no pacote, mas não devem ser apagados automaticamente.

## Conferência antes da limpeza

Execute `git status --short` e confira se os candidatos são ignorados e não rastreados:

```powershell
git ls-files .angular dist node_modules playwright-report test-results *.log *.zip *.tgz
git status --short --ignored
```

No backend:

```powershell
git ls-files .vs bin obj artifacts *.log *.zip *.tgz *.user
git status --short --ignored
```

Se `git ls-files` listar um artefato, remova-o do índice em uma mudança revisada separadamente. Não use limpeza recursiva antes dessa conferência.

Scripts versionados em `tools/clean-workspace.ps1` operam em dry-run por padrão. Use `-Apply` somente após revisar a lista; `.git`, `.github` e `docs` são protegidos explicitamente.

## Limpeza local segura

Execute dentro da raiz correta de cada repositório. Os comandos abaixo usam somente nomes fixos e não alcançam `.git` ou `.github`.

Frontend:

```powershell
$root = (Resolve-Path .).Path
$targets = '.angular', 'dist', 'node_modules', 'playwright-report', 'test-results'
$targets | ForEach-Object {
  $path = Join-Path $root $_
  if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
}
Get-ChildItem -LiteralPath $root -File | Where-Object Extension -In '.log', '.zip', '.tgz' |
  Remove-Item -Force
```

Backend:

```powershell
$root = (Resolve-Path .).Path
$topLevel = '.vs', 'artifacts'
$topLevel | ForEach-Object {
  $path = Join-Path $root $_
  if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
}
Get-ChildItem -LiteralPath $root -Directory -Recurse |
  Where-Object { $_.Name -In 'bin', 'obj', 'artifacts' -and $_.FullName -notmatch '[\\/]\.git[\\/]' } |
  Sort-Object FullName -Descending |
  Remove-Item -Recurse -Force
Get-ChildItem -LiteralPath $root -File -Recurse |
  Where-Object {
    $_.FullName -notmatch '[\\/]\.git[\\/]' -and
    ($_.Extension -In '.log', '.zip', '.tgz', '.user')
  } | Remove-Item -Force
```

## Antes de gerar ZIP

1. Execute lint/build/testes aplicáveis.
2. Confira `git status --short` e `git diff --check`.
3. Confirme que `.env`, `*.local.md`, logs, pacotes, builds e dependências não entraram no arquivo.
4. Liste o conteúdo do ZIP antes de compartilhá-lo.
