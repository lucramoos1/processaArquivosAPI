# CsvProcessor API

## Descrição

API para processar dois arquivos CSV de alunos. A **planilha atual** contém a lista completa de alunos do curso. A **planilha antiga** é uma cópia anterior. A API identifica os **nomes novos** que existem na planilha atual mas não na antiga, e gera um arquivo final com todos os nomes (antigos + novos).

## Arquitetura

O projeto segue **Clean Architecture** com 4 camadas:

| Projeto | Responsabilidade |
|---|---|
| **CsvProcessor.Domain** | Interfaces (`ICsvReader`, `ICsvWriter`) — contratos sem dependência externa |
| **CsvProcessor.Application** | `CsvCompareService` — lê os dois arquivos em paralelo, identifica novos nomes e gera o resultado |
| **CsvProcessor.Infrastructure** | Implementações concretas de leitura/escrita CSV e registro de DI |
| **CsvProcessor.Api** | Controller HTTP que recebe os dois arquivos via `multipart/form-data` |

### Fluxo

```
[Cliente] → POST /api/csv/compare (planilhaAtual, planilhaAntiga)
         → CsvController
         → CsvCompareService.CompareAndGenerateAsync
           ├─ ICsvReader.ReadNamesAsync(planilhaAtual)  ──┐
           └─ ICsvReader.ReadNamesAsync(planilhaAntiga) ──┤ (em paralelo)
                                                          ▼
                                           Identifica novos nomes
                                           (existem na atual, não na antiga)
                                                          ▼
                                           Gera arquivo: antigos + novos
         ← planilha_atualizada.csv (download)
         ← Headers: X-Novos-Nomes, X-Total-Novos
```

## Como executar

```bash
cd CsvProcessor.Api
dotnet run
```

A API estará disponível em `http://localhost:5264` (ou a porta exibida no terminal).

### Swagger UI

Acesse `http://localhost:5264/swagger` no navegador para testar interativamente.

## Como testar via cURL

```bash
curl -X POST http://localhost:5264/api/csv/compare \
  -F "planilhaAtual=@Samples/planilha_atual.csv" \
  -F "planilhaAntiga=@Samples/planilha_antiga.csv" \
  -o planilha_atualizada.csv -v
```

### Arquivos de exemplo

Na pasta `Samples/` estão dois arquivos de exemplo:

**planilha_atual.csv** (lista completa atual)
```
Nome,Idade
João,30
Maria,25
Pedro,40
Ana,35
Carlos,28
Fernanda,32
Lucas,22
Beatriz,27
```

**planilha_antiga.csv** (cópia antiga)
```
Nome,Idade
João,30
Maria,25
Pedro,40
Ana,35
Carlos,28
Fernanda,32
```

### Resultado esperado (`planilha_atualizada.csv`)

```
Nome
Ana
Carlos
Fernanda
João
Maria
Pedro
Beatriz
Lucas
```

Os nomes **Beatriz** e **Lucas** são novos (existem na planilha atual mas não na antiga) e foram adicionados ao final.

Os headers de resposta também informam:
- `X-Novos-Nomes: Beatriz, Lucas`
- `X-Total-Novos: 2`

## Decisões técnicas

- **`HashSet<string>`** com `StringComparer.OrdinalIgnoreCase` para comparação O(1) e case-insensitive.
- **Leitura em paralelo** (`Task.WhenAll`) dos dois arquivos para melhor performance.
- **Detecção automática da coluna** — procura por header `Nome` ou `Name`; se não encontrar, usa a primeira coluna.
- **Sem dependência de biblioteca CSV externa** — parsing simples com `string.Split` (suficiente para CSVs sem campos com aspas/vírgulas internas).
- **Headers informativos** — a resposta inclui `X-Novos-Nomes` e `X-Total-Novos` para fácil verificação sem abrir o arquivo.
- **CORS por ambiente** — `appsettings.json` define o domínio de produção (Vercel); `appsettings.Development.json` define as origens locais.

---

## Deploy

### Backend → Railway

1. Faça push do repositório para o GitHub
2. No Railway, crie um novo projeto → **Deploy from GitHub repo**
3. Selecione o repositório e configure:

| Variável | Valor |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ASPNETCORE_URLS` | `http://0.0.0.0:$PORT` |

> O Railway injeta `$PORT` automaticamente. O `ASPNETCORE_URLS` garante que a API escute na porta correta.

4. Em **Settings → Networking → Generate Domain**, copie o domínio gerado (ex: `https://csvprocessor.up.railway.app`)

---

### Frontend → Vercel

No painel do Vercel, em **Settings → Environment Variables**, adicione:

| Variável | Valor |
|---|---|
| `VITE_API_URL` ou `REACT_APP_API_URL` | `https://csvprocessor.up.railway.app` |

---

## Frontend React — Levantamento de Integração

### 1. Configuração Base

**Instalar dependências:**
```bash
npm install axios
```

**Configurar variável de ambiente (`.env`):**
```env
REACT_APP_API_URL=http://localhost:5264
```

**CORS no backend (`Program.cs`) — obrigatório para React em porta diferente:**

O backend precisará ter CORS habilitado. Adicionar no `Program.cs`:
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .WithExposedHeaders("X-Novos-Nomes", "X-Total-Novos",
                                  "Content-Disposition");
    });
});

// antes de app.MapControllers():
app.UseCors("FrontendPolicy");
```

> ⚠️ `WithExposedHeaders` é obrigatório — sem ele o React não consegue ler os headers customizados `X-Novos-Nomes` e `X-Total-Novos`.

---

### 2. Contrato da API

| Campo | Valor |
|---|---|
| **Método** | `POST` |
| **URL** | `http://localhost:5264/api/csv/compare` |
| **Content-Type** | `multipart/form-data` |
| **Campo 1** | `planilhaAtual` — arquivo `.csv` (lista atual de alunos) |
| **Campo 2** | `planilhaAntiga` — arquivo `.csv` (cópia anterior) |
| **Limite de tamanho** | 50 MB por requisição |

**Resposta de sucesso (`200 OK`):**

| Campo | Valor |
|---|---|
| **Body** | Arquivo `planilha_atualizada.csv` (binary download) |
| **Content-Type** | `text/csv` |
| **Content-Disposition** | `attachment; filename=planilha_atualizada.csv` |
| **Header `X-Novos-Nomes`** | Nomes novos separados por vírgula ex: `Beatriz, Lucas` |
| **Header `X-Total-Novos`** | Quantidade de novos nomes ex: `2` |

**Respostas de erro:**

| Status | Motivo |
|---|---|
| `400 Bad Request` | Arquivo(s) não enviado(s) ou extensão inválida |

---

### 3. Exemplo de chamada com Axios

```javascript
// services/csvService.js
import axios from 'axios';

const API_URL = process.env.REACT_APP_API_URL;

export async function compararPlanilhas(planilhaAtual, planilhaAntiga) {
  const formData = new FormData();
  formData.append('planilhaAtual', planilhaAtual);
  formData.append('planilhaAntiga', planilhaAntiga);

  const response = await axios.post(`${API_URL}/api/csv/compare`, formData, {
    responseType: 'blob',           // necessário para receber o CSV como arquivo
    headers: {
      'Content-Type': 'multipart/form-data',
    },
  });

  const novosNomes = response.headers['x-novos-nomes'];  // "Beatriz, Lucas"
  const totalNovos = response.headers['x-total-novos'];  // "2"
  const blob       = response.data;                      // arquivo CSV

  return { blob, novosNomes, totalNovos };
}
```

---

### 4. Componente React — estrutura mínima

```jsx
// components/CsvUploader.jsx
import { useState } from 'react';
import { compararPlanilhas } from '../services/csvService';

export default function CsvUploader() {
  const [planilhaAtual, setPlanilhaAtual]   = useState(null);
  const [planilhaAntiga, setPlanilhaAntiga] = useState(null);
  const [resultado, setResultado]           = useState(null);
  const [loading, setLoading]               = useState(false);
  const [erro, setErro]                     = useState(null);

  async function handleSubmit(e) {
    e.preventDefault();
    setErro(null);
    setResultado(null);
    setLoading(true);

    try {
      const { blob, novosNomes, totalNovos } = await compararPlanilhas(
        planilhaAtual,
        planilhaAntiga
      );

      // gera link de download automático
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = 'planilha_atualizada.csv';
      link.click();
      URL.revokeObjectURL(url);

      setResultado({ novosNomes, totalNovos });
    } catch (err) {
      const msg = err.response?.data || 'Erro ao processar os arquivos.';
      setErro(msg);
    } finally {
      setLoading(false);
    }
  }

  return (
    <form onSubmit={handleSubmit}>
      <div>
        <label>Planilha Atual (lista completa)</label>
        <input
          type="file"
          accept=".csv"
          onChange={e => setPlanilhaAtual(e.target.files[0])}
          required
        />
      </div>

      <div>
        <label>Planilha Antiga (cópia anterior)</label>
        <input
          type="file"
          accept=".csv"
          onChange={e => setPlanilhaAntiga(e.target.files[0])}
          required
        />
      </div>

      <button type="submit" disabled={loading}>
        {loading ? 'Processando...' : 'Comparar e Baixar'}
      </button>

      {erro && <p style={{ color: 'red' }}>{erro}</p>}

      {resultado && (
        <div>
          <p>✅ Download iniciado!</p>
          <p>Novos alunos adicionados: <strong>{resultado.totalNovos}</strong></p>
          {resultado.novosNomes && (
            <p>Nomes: <strong>{resultado.novosNomes}</strong></p>
          )}
        </div>
      )}
    </form>
  );
}
```

---

### 5. Checklist de integração

- [ ] CORS habilitado no backend com `WithExposedHeaders("X-Novos-Nomes", "X-Total-Novos", "Content-Disposition")`
- [ ] `.env` com `REACT_APP_API_URL` apontando para a porta correta
- [ ] `axios` instalado no projeto React
- [ ] `responseType: 'blob'` na chamada do Axios (obrigatório para download de arquivo)
- [ ] Headers lidos com **letras minúsculas** no Axios (`response.headers['x-novos-nomes']`)
- [ ] `URL.createObjectURL` + `URL.revokeObjectURL` para não vazar memória no download
