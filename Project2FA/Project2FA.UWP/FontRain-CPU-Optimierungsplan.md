# Plan zur Senkung der Prozessorlast bei FontRain

## Ziel

Die Prozessorlast des Matrix-Rain-Effekts verringern, ohne Win2D aufzugeben. Die native Win2D-Textdarstellung soll erhalten bleiben; ein vorhandener GPU-Shaderpfad kann als optionale, CPU-sparende Variante dienen.

## Ausgangslage

`Shader.Renderers/FontRain/FontRainRenderer.cs` verwendet standardmäßig den Win2D-Textpfad (`useWin2DFont = true`). Pro Frame durchläuft dieser die Glyphenzellen und zeichnet aktive Zeichen einzeln mit `DrawTextLayout`. Die Glyphen-Layouts werden bereits zwischengespeichert. Der Hauptaufwand dürfte daher in der wiederholten Zellberechnung und den vielen Zeichen-Aufrufen liegen.

Ein `PixelShaderEffect<FontRainShader>`-Pfad ist ebenfalls vorhanden und wird über Win2D gezeichnet. Dieser Pfad berechnet Bildpunkte im Shader, verwendet aber eine feste Bitmap-Schrift statt der nativen Win2D-Schrift. Er ist jetzt über `UseWin2DFont` auswählbar; der Standard bleibt die native Win2D-Schrift.

## Vorgehen

### 1. Ausgangswerte erfassen

- CPU- und GPU-Auslastung, Renderzeit und Bildrate bei festgelegter Fenstergröße und festen Effekt-Einstellungen messen.
- Messwerte in beiden Darstellungsmodi erfassen, sobald der Shaderpfad auswählbar ist.
- Sicherstellen, dass die Last tatsächlich vom `FontRainRenderer` verursacht wird.

### 2. Vorhandenen Shaderpfad als optionale Variante prüfen

- Einen auswählbaren Modus für native Win2D-Schrift und Shaderdarstellung vorsehen.
- Die CPU-Ersparnis des Shaderpfads gegen GPU-Auslastung und sichtbare Unterschiede abwägen.
- Die native Win2D-Textdarstellung weiterhin verfügbar halten; den Shaderpfad nur bevorzugen, wenn die Schriftoptik akzeptabel ist und die Messwerte eine Entlastung zeigen.

### 3. Nativen Win2D-Textpfad optimieren

Falls die native Schrift wichtig ist:

- Werte, die pro Spalte gleich bleiben (zum Beispiel Hashes, Stream-Längen und Farbanteile), aus der inneren Zeilenschleife herausziehen.
- Zahl der bearbeiteten Zellen und Zeichenaufrufe reduzieren, ohne den Effekt ungewollt sichtbar zu verändern. Eine größere Glyphenzelle verringert beispielsweise die Zahl der zu bearbeitenden Zellen.
- Prüfen, ob eine mit Win2D gerenderte Glyphen-Textur einzelne `DrawTextLayout`-Aufrufe ersetzen kann. Schriftbild und Speicherbedarf dabei mitprüfen.

Die Schleife im nativen Textpfad beschränkt sich jetzt auf Zeilen, die zu mindestens einem der beiden Streams gehören. Eine niedrigere `Density` kann dadurch auch die Zahl der geprüften Zeilen reduzieren; die Zahl der Spalten bleibt davon unberührt.

### 4. Unnötige Animationsarbeit vermeiden

- Prüfen, ob sich die Bildrate mit der eingesetzten Win2D-Version begrenzen lässt.
- Die Animation pausieren, wenn sie nicht sichtbar ist. Beim Entladen wird der Canvas bereits pausiert.

### 5. Änderungen vergleichend validieren

- Beide Modi bei derselben Auflösung und denselben Einstellungen messen.
- CPU-Entlastung, GPU-Auslastung, Bildrate und Darstellung vergleichen.
- Die native Win2D-Schrift sowie ein repräsentatives Spektrum an Glyphenzellen, Geschwindigkeiten und Dichten prüfen.
- Den Shaderpfad nur dann bevorzugen, wenn er die CPU messbar entlastet und die geänderte Schriftoptik akzeptabel ist.

## Priorität

Zuerst den vorhandenen Shaderpfad messbar mit dem bisherigen Textpfad vergleichen. Anschließend den gewählten Pfad gezielt optimieren. So bleibt Win2D erhalten, ohne die native Textdarstellung ersatzlos aufzugeben.

## Umsetzungsstand

- Umgesetzt: `UseWin2DFont` als Dependency Property; `true` erhält die bisherige Standarddarstellung, `false` wählt den Win2D-Shaderpfad.
- Umgesetzt: spaltenweite Streamwerte und Basisfarbe werden nicht mehr in der inneren Zeilenschleife berechnet.
- Umgesetzt: Textlayout-Versätze werden beim Erzeugen der Layouts zwischengespeichert.
- Umgesetzt: im Textpfad werden nur potenziell aktive Zeilen geprüft.
- Noch erforderlich: auf Zielgeräten CPU, GPU, Bildrate und Darstellung in beiden Modi messen. Eine Glyphen-Textur und eine Änderung der Bildrate sollten erst nach diesem Vergleich umgesetzt werden.
