# Assets de Motio

Generados con la herramienta integrada `image_gen`, no con la CLI. El usuario autorizó generar nuevos recursos inspirados en las referencias que compartió. Copias definitivas dentro del proyecto:

- `ios/Motio/Resources/Assets.xcassets/WelcomeBackground.imageset/welcome.png`
- `ios/Motio/Resources/Assets.xcassets/BrandIcon.imageset/brand.png`
- `ios/Motio/Resources/Assets.xcassets/AppIcon.appiconset/AppIcon.png` (exportación mecánica a 1024 × 1024 del icono).

## Prompt del fondo

Use case: photorealistic-natural. Asset type: full-screen iPhone onboarding background for Motio, vehicle care app. Generate a new premium photographic image inspired by a peaceful mountain-lake road at sunrise, a silver modern crossover SUV and black naked motorcycle together on a roadside overlook. Portrait 9:19.5 composition. Upper 45 percent is calm blue sky and distant mountains, ample uncluttered negative space for white app title added in code. Vehicles together in lower middle, fully in frame with breathing space on both sides; SUV left, motorcycle right, bottom 20 percent asphalt for buttons added in code. Warm morning sun, alpine lake, pine forest, distant peaks, realistic refined automotive photography. Blue, silver, pine green, warm golden accents. No text, no logos, no watermark, no UI, no device frame. Deliver one tall image.

## Prompt del icono

Use case: logo-brand. Asset type: iOS app icon master for Motio vehicle care app. Generate a single square 1024x1024 image, edge-to-edge opaque rich deep cobalt blue background with subtle cyan light from upper left. One bold centered capital M formed by a flowing smooth folded ribbon; left rising stroke resembles a blue road with three short white lane dashes; right and middle folded faces icy white into sky blue. Premium restrained dimensional glossy glass material, clean silhouette, elegantly minimal, strong legibility at tiny sizes. Symbol fills central 68 percent of canvas. Inspired by a blue M road monogram vehicle care brand. Full bleed square background; DO NOT draw an outer rounded app tile, outer border, or corners (iOS applies mask). No words, no typography except the M symbol, no watermark, no extra objects, no icon presentation sheet, no mockup. Deliver exactly one square icon.

El texto de bienvenida se dibuja con SwiftUI, no forma parte del bitmap. Las superficies y controles respetan modo oscuro y Liquid Glass nativo. La imagen de bienvenida es decorativa y se excluye del árbol de accesibilidad.
