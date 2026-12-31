# ThermoDeck

Painel de Windows que mostra temperatura, clock, consumo, ventoinhas e FPS, e ajusta o clock máximo do processador. Nos notebooks compatíveis, controla também as ventoinhas.

![Painel do ThermoDeck](imagens/painel.png)

## O que faz
- Quatro modos prontos: Silencioso, Equilíbrio, Jogo e Fritadeira.
- Clock máximo ajustável, sem mexer na BIOS.
- Dados por cima do jogo em coluna, faixa ou painel.
- Modo leve: com jogo em tela cheia, pausa os gráficos, o FPS e a planilha para não pesar.
- Planilha diária e aviso quando o calor freia o desempenho.
- Português e inglês.

## Instalar
1. Baixe `ThermoDeck-Instalador` na página de [Releases](https://github.com/studiosvouves-oss/ThermoDeck/releases/latest).
2. Abra o arquivo e siga a tela.

O instalador não tem assinatura digital paga, então o Windows pode mostrar um aviso. Clique em **Mais informações** e em **Executar assim mesmo**. O SHA-256 de cada arquivo aparece na página do lançamento.

O programa pede administrador para ajustar o clock e ler o FPS.

## Requisitos
- Windows 10 ou 11 de 64 bits
- .NET Framework 4.7.2 ou mais novo

## Compatibilidade
| Recurso | Onde funciona |
|---|---|
| Controle de ventoinhas | Testado só no Acer Nitro 5 AN515-57 |
| Temperatura do processador | Notebooks Acer compatíveis. Nos outros, só quando o Windows informa |
| Clock, uso, memória e FPS | Feito para qualquer computador com os requisitos; testado até agora em dois notebooks |
| Temperatura e consumo da placa de vídeo | Placas NVIDIA e AMD (o consumo em AMD ainda não foi testado em placa real) |

O que o computador não informa fica escondido. O limite de clock não vale na bateria.

## Atualizações e privacidade
O programa consulta a página de Releases deste repositório ao abrir e a cada 6 horas. Se houver versão nova, baixa, confere o SHA-256 e instala, sem interromper jogo em tela cheia. Dá para desligar em **Opções > Atualização**. Fora isso, não usa a internet nem envia dados.

## Compilar
Precisa de Python 3 e do .NET Framework 4.8, que já vem no Windows 11.

```powershell
powershell -ExecutionPolicy Bypass -File codigo\compilar.ps1
```

O programa vai para `C:\ThermoDeck` e o instalador, para a pasta `instalador`.

## English
ThermoDeck is a Windows panel for temperature, clock, power, fans and FPS. It also sets the maximum processor clock. Fan control has only been tested on the Acer Nitro 5 AN515-57. The app follows your Windows language and is available in Portuguese and English. Download the installer from [Releases](https://github.com/studiosvouves-oss/ThermoDeck/releases/latest).

## Autor
**Lucas Wendesson | Studio Vouves**
Web Designer | Editor | UX/UI

## Licença
[GPL-3.0](LICENSE). Você pode usar, estudar e modificar. Quem distribuir uma versão modificada precisa abrir o código e manter os créditos.
