# Motio Design System & UI/UX Master Guidelines

## Jerarquía de Decisiones
1. Apple Human Interface Guidelines (HIG)
2. Usabilidad y accesibilidad (Dynamic Type, VoiceOver, Reduce Motion, contraste)
3. Motio Design System (consistencia visual, componentes, colores, tipografía)
4. Patrones nativos de iOS 26 (Liquid Glass solo con sentido semántico: toolbars, navegación, sheets, controles flotantes)
5. Impeccable (quality gate visual: eliminar cards dentro de cards, decoraciones gratuitas, badges redundantes)
6. Emil Kowalski / Motion Principles (animaciones con propósito explicativo, números con transiciones sutiles, springs naturales, rápidas e interruptibles)
7. Taste Skill (DESIGN_VARIANCE: 6/10, MOTION_INTENSITY: 5/10, VISUAL_DENSITY: 3/10, generoso espacio negativo)
8. UI/UX Pro Max (conocimiento de patrones, sin caer en UI web o dashboards SaaS)

## Principio Fundamental
**El protagonista absoluto de Motio es EL VEHÍCULO.**
- La información se construye alrededor del vehículo, no de widgets ni de cards decorativas.
- Responde en menos de 3 segundos: *"¿Cómo está mi vehículo?"*.

## Identidad Visual
- **Paleta**: Navy / Dark Automotive, Electric Blue, superficies neutras limpias.
- **Semántica de Estado**: Verde (Al día / Excelente), Ámbar/Naranja (Próximo), Rojo (Vencido/Atención). Siempre acompañados de etiqueta textual.
- **Tipografía**: San Francisco, jerarquías nítidas, datos clave (kilometraje, días restantes, porcentaje) con énfasis tipográfico legible.
- **Iconografía**: SF Symbols nativos exclusivos.
- **Liquid Glass**: Solo donde aporta valor contextual o de capa (navigation bar, toolbar, floating actions, sheets), nunca aplicado indiscriminadamente a todo el contenido.

## Quality Gate (Impeccable)
Antes de dar por concluida cualquier vista o componente:
- ¿Este elemento realmente necesita existir?
- Eliminar contenedores redundantes, bordes innecesarios y textos decorativos.
- Verificar consistencia en Light Mode y Dark Mode.
- Asegurar cero regresiones en accesibilidad y Dynamic Type.
