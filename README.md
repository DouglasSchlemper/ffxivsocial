# FFXIV Social

Plugin pessoal para Dalamud API 15. Escolhe uma saudação ou despedida aleatória e envia **somente quando você pede**, no chat de grupo `/p`.

Não detecta duties, não envia ao carregar, não faz chamadas a IA e não precisa de serviço externo. O repositório pode ser privado: o Dalamud carrega o plugin localmente. Não é necessário publicar no catálogo de plugins.

## Usar no jogo

| Comando | Resultado |
| --- | --- |
| `/social` | Abre a janela de configuração |
| `/social hey` ou `/socialhey` | Envia uma saudação no grupo |
| `/social bye` ou `/socialbye` | Envia uma despedida no grupo |
| `/social preview hey` | Mostra uma saudação só para você |
| `/social preview bye` | Mostra uma despedida só para você |

Crie dois macros em **System > User Macros** e coloque-os na hotbar:

**Oi**
```text
/social hey
```

**Tchau**
```text
/social bye
```

Não acrescente `/p`: o plugin já seleciona o canal. Use o tchau **antes de sair do grupo**. Os comandos nunca enviam no `/say`, `/shout`, `/alliance` ou `/tell`.

## Editar as frases

Abra `/social`. Nas abas **Oi** e **Tchau**, escreva uma frase por linha e clique em **Salvar lista**. A interface é em português; as 24 frases iniciais são em inglês para uso em grupos internacionais. Você pode substituí-las por frases em outros idiomas.

- Cada lista tem seu próprio sorteio embaralhado. Todas as frases válidas são usadas antes de repetir. Evita também repetir a última frase na virada do ciclo, quando há mais de uma opção.
- Prévias são locais e usam sorteios separados; não consomem as frases dos envios ao grupo.
- Linhas vazias e duplicadas são ignoradas. Lista vazia salva desativa aquele tipo de envio.
- O botão de frases padrão só preenche o editor: é preciso salvar para aplicar.
- Mudanças no editor sem salvar ficam na memória enquanto o plugin estiver carregado.
- O intervalo padrão de 3 segundos é compartilhado entre oi e tchau, evitando dois envios em cliques seguidos. Pode ser ajustado entre 2 e 30 segundos.
- Frases são texto simples, sem comandos, quebras de linha ou payloads. Máximo de 480 bytes UTF-8 por frase. O jogo ainda verifica os caracteres aceitos antes do envio.
- Sem grupo, durante carregamentos ou cutscenes, o comando é recusado; ele **não fica aguardando para enviar depois**.
- A ordem dos sorteios reinicia quando o plugin é recarregado. As listas são preservadas.

Configurações e listas pessoais ficam em `~/.xlcore/pluginConfigs/FFXIVSocial.json` no XIVLauncher Linux. Não são publicadas neste repositório. Faça backup desse arquivo se personalizar as frases.

## Instalação local no XIVLauncher Linux

Para o protótipo, basta carregar a DLL como plugin de desenvolvimento:

1. Compile com `bash scripts/build.sh` (ou use um pacote já compilado).
2. Com o FFXIV fechado, execute `python3 scripts/install-local.py`.
3. Abra o jogo. Em `/xlplugins`, procure **FFXIV Social** na seção de plugins de desenvolvimento e habilite-o se estiver desativado.
4. Teste `/social` e `/social preview hey`. A prévia não envia nada para o grupo.
5. Em um grupo, use o macro para confirmar o envio real.

O instalador faz backup da configuração do Dalamud, copia apenas o plugin para `~/.xlcore/devPlugins/FFXIVSocial/`, habilita o modo de desenvolvimento e registra o caminho da DLL. Ele não envia mensagens e não altera configurações dos outros plugins. A pasta tem esse nome por organização; é o registro explícito em **Dev Plugin Locations** que permite o carregamento.

Também é possível registrar manualmente em `/xlsettings` > **Experimental** > **Dev Plugin Locations**, habilitando o modo de desenvolvimento se necessário. Selecione a DLL do plugin. No Wine, o caminho começa com `Z:\home\...`.

Para remover, desabilite o plugin, remova sua entrada em **Dev Plugin Locations** e apague a pasta `FFXIVSocial` instalada. Preserve `pluginConfigs/FFXIVSocial.json` se quiser guardar suas frases.

## Compilar e verificar

Requisitos: .NET SDK 10, Python 3 para os scripts e as bibliotecas do Dalamud API 15 distribuídas pelo XIVLauncher.

```bash
bash scripts/test.sh
bash scripts/build.sh
```

Os scripts procuram `dotnet` no PATH e, se necessário, na instalação local em `~/.local/share/ffxivsocial/dotnet`. O SDK pode ser instalado sem mudar o .NET/Wine do jogo usando o instalador oficial da Microsoft.

`DALAMUD_HOME` pode apontar para outra instalação do Dalamud. Por padrão, o build procura a versão indicada por `~/.xlcore/dalamud/Hooks/dev`, o padrão oficial do SDK no Linux.

A saída é `artifacts/FFXIVSocial-0.1.0.1.zip`, contendo DLL e manifest. O workflow do GitHub também executa os testes, compila e disponibiliza o ZIP como artefato da execução em **Actions**, inclusive em repositórios privados.

Os testes executam a lógica de validação, sorteio e cooldown sem abrir o jogo ou enviar chat. Também salvam a configuração em arquivo e a carregam repetidamente com o mesmo leitor JSON usado pelo Dalamud, verificando frases personalizadas e listas vazias. Por isso, os testes precisam das bibliotecas do Dalamud, como o build. Compilar não comprova a integração nativa: carregar a interface e enviar no `/p` ainda precisam de verificação dentro do FFXIV. Atualizações do jogo/Dalamud podem exigir recompilação ou ajustes.

### Correção 0.1.0.1

Corrige o retorno das frases de exemplo ao recarregar o plugin ou reiniciar o jogo. Listas salvas substituem as listas iniciais, em vez de serem acrescentadas a elas. Isso inclui listas vazias. Frases de exemplo que já tenham sido gravadas em versões anteriores podem ser removidas uma última vez pelo editor e salvas; a correção não apaga frases automaticamente.

## Estrutura

- `FFXIVSocial/Plugin.cs`: comandos, verificações de estado e integração com o Dalamud.
- `FFXIVSocial/PartyChat.cs`: envio ao chat do jogo após validação.
- `FFXIVSocial/ConfigWindow.cs`: editor das listas e prévias locais.
- `FFXIVSocial/Core/`: regras de texto, frases padrão, sorteio e cooldown.
- `FFXIVSocial.Tests/`: verificações independentes do jogo.

Este protótipo não tem atualização remota automática nem telemetria. Manter o código público não limita quem consegue lê-lo ou copiá-lo; para privacidade, use a opção **Settings > General > Danger Zone > Change repository visibility** do GitHub. A instalação local continua funcionando.
