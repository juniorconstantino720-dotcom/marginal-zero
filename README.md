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
7 carros japoneses + tuning (motor/pneus/suspensão) só com créditos do jogo.
Carro inicial **Kaze Coupe 34** (estilo cupê japonês anos 90, azul com faixas
prata próprias), hatch, sedã turbo, roadster, kei van, drift GT e cupê anos
70 — modelos CC0 da Mint/Kenney otimizados para iPhone, créditos em
`docs/creditos-carros.md`. Física estilo CarX adaptada ao mobile:
transferência de peso, aderência por eixo, drift controlável com
contra-esterço, câmbio automático 6 marchas com RPM/curva de torque,
freio de mão, downforce/arrasto, dano por impacto com reparo na garagem e
sensação de velocidade por FOV.
