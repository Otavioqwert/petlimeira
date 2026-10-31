# Correção do tooltip do Grid

- Desativado o tooltip nativo de células do DataGridView (`ShowCellToolTips = false`).
- Mantido apenas um ToolTip customizado para o texto completo.
- O tooltip anterior é ocultado antes de mostrar o próximo.
- Ao sair da célula, o timer é cancelado e o tooltip é escondido imediatamente.
