# Marginal Zero

Simulador de corrida de rua original para iPhone, inspirado nos padrões do gênero
(mundo aberto, drift, garagem/tuning, corridas de rua), sem copiar assets, nomes,
mapa ou carros licenciados de nenhum outro jogo.

**Sem paywall:** carros, estradas, tuning e conteúdo são liberados jogando
(créditos ganhos com drift, checkpoints e distância). Nada é vendido.

## Identidade fixa (não mudar)

- Bundle ID: `com.junior9yz.marginalzero`
- Source: `com.junior9yz.marginalzero.source`
- URL da source: https://juniorconstantino720-dotcom.github.io/marginal-zero/source.json
- Repo: https://github.com/juniorconstantino720-dotcom/marginal-zero (público)

## Build iOS

GitHub Actions (`.github/workflows/ios-ipa.yml`) com Unity 6000.6.10f1/GameCI gera
IPA **assinada** (profile do bundle `com.junior9yz.marginalzero`, pinado por SHA-256 no workflow) na release `ios-build-<run>` e atualiza `docs/source.json`
com versão/tamanho/URL reais. O Junior IPAS instala/atualiza pela source; profile free expira em 7 dias e precisa renovar.

Secrets necessários neste repo (Settings > Secrets and variables > Actions):
`UNITY_EMAIL` e `UNITY_PASSWORD` da conta Unity (ou `UNITY_LICENSE`).
Valores de secrets de outro repo não são copiáveis pelo GitHub.

## Protótipo atual

Cidade aberta com grade de ruas + marginal, prédios, postes, árvores, tráfego,
checkpoint de corrida, carro com física arcade-simulada (acelerar, frear/ré,
direção, freio de mão/drift, nitro ganho no drift, câmbio automático com RPM),
câmera chase e interna, HUD touch, minimapa, ciclo dia/noite e garagem com
5 carros + tuning (motor/pneus/suspensão) só com créditos do jogo.
