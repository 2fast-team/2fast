# Plan: Uno-CollectionView für UWP kompatibel machen

## Ausgangslage

Im Ordner `Controls/CollectionView` liegen die drei an Uno angelehnten Klassen `CollectionViewGroup`, `CollectionViewSource` und `CollectionView`. Die Uno-Implementierungen nutzen Uno-spezifische Hilfsklassen und Erweiterungen. Ziel ist die gruppierte Darstellung in den UWP-Projekten ohne diese Abhängigkeiten und ohne Reflection.

Die `Views/SettingPage.xaml` stellt Dependency-Gruppen mit `ItemsPath="Items"` dar. Die eigene Quelle wird im Code-behind verwaltet; XAML bindet an die CLR-Gruppenmodelle.

## Erforderliche Änderungen

1. **Zielprojekte und gewünschtes Verhalten festlegen**
	  - Beide Projekte unterstützen: das klassische `Project2FA.UWP.csproj` und `Project2FA.UWPNet.csproj`.
   - Benötigte Funktionen festhalten: gruppierte Darstellung, Zugriff auf `View` und `CollectionGroups`, Navigation des aktuellen Elements und Aktualisierung bei Änderungen an der Quelle.

2. **UWP-`CollectionGroups` nicht als kompatible Standardlösung voraussetzen**
   - In dieser Anwendung ist `CollectionGroups` für UWP sowie für .NET 10/11 nicht kompatibel, da die erforderliche Implementierung intern Reflection verwendet.
   - Deshalb nicht davon ausgehen, dass die eingebaute `Windows.UI.Xaml.Data.CollectionViewSource` beziehungsweise deren `ICollectionView.CollectionGroups` den Anwendungsfall zuverlässig abdeckt.
   - Vor der Umsetzung die konkrete Reflection-Abhängigkeit und deren Auswirkungen auf beide Projektvarianten verifizieren. Die Lösung muss ohne diese Abhängigkeit funktionieren; native UWP-Typen können weiterhin für andere passende Teile verwendet werden.

3. **`CollectionViewGroup` UWP-tauglich implementieren**
   - Die Gruppe nutzt einen eigenen CLR-Wrapper statt `ICollectionViewGroup`, damit keine native `CollectionGroups`-Reflection erforderlich ist.
   - `Group`, `GroupName` und `GroupItems` werden über einen expliziten Datenvertrag bereitgestellt; `ItemsPath` wird ohne Uno-`BindingPath` und Reflection unterstützt (aktuell nur `Items`).
	  - XAML bindet direkt an das Gruppenmodell; die interne View hält eigene Wrapper für flache Enumeration und Änderungsbeobachtung.

4. **`CollectionViewSource` portieren**
   - `Source`, `IsSourceGrouped` und `ItemsPath` sind bindbare CLR-Eigenschaften; Änderungen erzeugen die View neu.
   - Die View-Eigenschaft ist für XAML-Bindings zugänglich; Uno-Dependency-Property-Helfer und `InitializeBinder()` wurden entfernt.

5. **`CollectionView` portieren**
   - Die View ist eine eigene `ObservableCollection<object>` mit Gruppenliste und flacher Enumeration, ohne Uno- oder native `ICollectionView`-Implementierung.
   - Die aktuelle Position und Navigation werden unterstützt.
   - Änderungen an Quellgruppen und Gruppenitems aktualisieren die Ansichten; nicht unterstütztes `ItemsPath` wird explizit abgewiesen.

6. **XAML und Projektintegration anpassen**
	  - Die Quelle wird im Code-behind erzeugt, damit der .NET-10-XAML-Compiler keine eigenen XAML-Typen registrieren muss.
   - `SettingPage.xaml` rendert Gruppen mit einer äußeren `ListView` und deren Elemente jeweils in einer inneren `GridView`.
   - Die Dateien werden im klassischen Projekt explizit eingebunden; das SDK-Projekt nimmt sie über seine Standard-Compile-Glob auf.

7. **Verhalten und Builds verifizieren**
	  - Der Build des klassischen `Project2FA.UWP.csproj` ist erfolgreich.
   - Der .NET-10-Build konnte in dieser Umgebung nicht abschließend verifiziert werden: Das Projekt ist nicht in der geladenen Visual-Studio-Lösung; der direkte CLI-Build erzeugt keine UWP-XAML-Generated-Dateien. Außerdem meldet die Wiederherstellung einen vorhandenen Paket-Downgrade von `System.Security.Cryptography.ProtectedData` (11.0.0 auf 10.0.14).
   - Leere und gruppierte Quellen sowie Änderungen durch Hinzufügen, Entfernen, Ersetzen, Verschieben und Zurücksetzen testen.
   - Prüfen, dass `ItemsPath="Items"` die erwarteten Gruppenelemente liefert und bestehende `x:Bind`-Bindings gültig bleiben.
   - Insbesondere sicherstellen, dass die Lösung keine Reflection-Abhängigkeit für `CollectionGroups` voraussetzt.

## Referenzimplementierungen

- [Uno `CollectionViewGroup.cs`](https://github.com/unoplatform/uno/blob/master/src/Uno.UI/UI/Xaml/Data/CollectionViewGroup.cs)
- [Uno `CollectionViewSource.cs`](https://github.com/unoplatform/uno/blob/master/src/Uno.UI/UI/Xaml/Data/CollectionViewSource.cs)
- [Uno `CollectionView.cs`](https://github.com/unoplatform/uno/blob/master/src/Uno.UI/UI/Xaml/Data/CollectionView.cs)

Die Referenzen dienen als Verhaltensvorlage. Uno-interne Typen, Namespaces und Erweiterungsmethoden dürfen nicht ungeprüft übernommen werden.
