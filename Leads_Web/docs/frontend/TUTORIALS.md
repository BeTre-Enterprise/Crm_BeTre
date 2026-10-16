# Tutoriais e onboarding

Atualizado em: 2026-06-19

## Estrutura

- Registry: `src/app/core/tutorials/tutorial.registry.ts`.
- Serviço/provider controla tour global, contextual, versão e conclusão.
- UI usa overlay/spotlight, progresso, voltar/próximo/pular/concluir e tecla Escape.
- Header expõe ajuda para tour geral e da tela atual.
- Seletores são `data-tour`; nunca localizar passos por texto visual.

## Comportamento

- Primeiro login abre onboarding quando a versão ainda não foi concluída.
- Reabertura manual começa no primeiro passo, não no passo previamente fechado.
- Spotlight deve manter o alvo legível, dentro do viewport e sem flash de posicionamento inicial.
- Mobile pode trocar alvo da sidebar pelo botão do menu.
- Persistência atual possui fallback local; persistência integral no backend continua evolução futura.

## Ao adicionar tela

1. Adicionar seletores estáveis aos elementos reais.
2. Registrar tour curto: propósito, ações, filtros, leitura e próximo fluxo.
3. Validar desktop/mobile, viewport pequeno, scroll e fechamento por Escape/clique.
4. Garantir que o alvo não fique desfocado e que tooltip não seja cortado.
