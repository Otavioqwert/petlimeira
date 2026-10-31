# PetLimeira

Sistema de gestão para pet shop em **Windows Forms + C#/.NET 8 + MySQL**.

Cadastros de clientes, pets, fornecedores, produtos, serviços, agendamentos, funcionários
e usuários, com login, importação/exportação CSV e backup.

## Rodar

```bash
dotnet build
dotnet run
```

Pré-requisitos: .NET SDK 8+ e MySQL/MariaDB em `127.0.0.1:3307` (config em `Data/database.json`).
Na primeira execução o próprio sistema cria o banco `petlimeira` e todas as tabelas.

Se ainda não houver usuário: **Sistema → Usuários do sistema** → criar → entrar.

## Verificar

```bash
bash verificar.sh
```

Roda o build e o harness (banco descartável + leitura no banco real).

## Documentação

A documentação técnica completa — arquitetura, modelo de dados, o CRUD genérico,
receita para criar telas novas, bugs corrigidos e dívidas conhecidas — está em
**[DOCUMENTACAO.md](DOCUMENTACAO.md)**.

## Mapa rápido

```
Program.cs      → inicializa banco, login, janela principal
Data/           → conexão, bootstrap, ListarTabela, schema SQL
Services/       → CrudService (SQL parametrizado), CSV, backup, snapshot, hash
Forms/CrudForm  → motor genérico de CRUD (grid + editor + busca + validação)
Forms/Cadastro  → cada tela é só uma lista de CampoCrud
UI/             → UiKit (paleta), ícones, botão arredondado
Docs/historico/ → READMEs de iterações antigas (referência histórica)
```
