# Technische overdracht van het bosgedeelte

## Speelbare route

Na de crash vindt Mass de bril van de chauffeur. Door de busdeur begint Chapter 2 op een aparte locatie. De speler volgt het pad naar de Ranger Station, klopt met E aan en loopt naar binnen. De boswachter en de hond zijn zichtbaar zodra de deur open is. Equip de bril, ga dichtbij de hond staan en druk op E wanneer het interactievenster verschijnt. De zaklamp kan vanaf het cabin-gesprek op tafel worden opgepakt.

De hond leidt daarna door de achtertuin en over het bospad. De verdwijning van de boswachter heeft een optioneel gesprek dat afhangt van waar de speler kijkt of loopt. Bij het landgoed trekken de vrienden het hek open. Na de Chapter 3-titel kan de speler de voordeur openen en de hal betreden.

## Inspector en verhaaldata

| Instelling | Gebruik |
| --- | --- |
| Forest Trailhead Point en Ranger House Point | Route- en cabinmarkering voor de boslocatie |
| Ranger House Prefab | Prefab van de Ranger Station. De +Z-as wijst vanaf de voordeur naar binnen. |
| Old House Prefab | Huis achter het grote hek. De ingang van Country house wordt uitgelijnd met het pad. |
| WinterForestPalette | Bomen, struiken, grondlagen, rotsen en materialen voor dorp en bos |
| Interior Volumes | Optionele trigger-volumes voor de overgang tussen buitenlicht en donkere interieurs |
| Boys Dialogue Volume | Volume van de drie stemmen tijdens het uittypen van hun regels |

De uitbreidingswijken in het dorp staan als prefab in SampleScene. Bos, tuin, hekroute en het landhuis worden bij de bijbehorende verhaalovergangen opgesteld vanuit scène- en prefabgegevens.

Actieregels uit [NeverMissTheBusStory.txt](Assets/Resources/NeverMissTheBusStory.txt) worden gekoppeld aan herkenbare zinnen in de regiecode. Wijzigingen aan een actieregel moeten ook in de code worden verwerkt. Stel bij wijzigingen aan gesproken tekst de bijbehorende scène, rol en tekstsleutel in [BoysDialogueCues.json](Assets/Resources/BoysDialogueCues.json) opnieuw af.

## QA-checklist

- Start een nieuwe run. Controleer Chapter 1, de schoolgrond, instappen, zitten en de busgesprekken.
- Wacht na de crash op het Shift-doel. Loop naar de chauffeursstoel en controleer de brilprompt van veraf, van dichtbij en achter een obstakel.
- Pak een tweede item terwijl je iets vasthoudt. Controleer de oppakanimatie, het hotbarslot en de lichtstatus van een uitgeruste zaklamp.
- Spring vlak voor een gesprek. Controleer of Mass landt tijdens de dialoog en pas na het gesprek weer kan lopen.
- Verlaat de bus in beide richtingen. Controleer de hoofdstukintro, de routegrenzen en het gedrag van de volgers bij sprinten, bukken en stilstaan.
- Klop op de cabin-deur, loop naar de hond, toon de uitgeruste bril en pak de zaklamp van tafel. Test zowel meteen doorlopen als terugkijken naar de verdwenen boswachter.
- Volg de hond door tuin, bospad en landgoedhek. Controleer de Chapter 3-titel, het pad, de treden en de doorgang naar de hal.
- Sla op en herlaad in Chapter 3. Controleer de zaklamp en de voordeurstatus. Pauzeer tijdens een getypte dialoogregel en hervat.

De [Forest-smoketest](Assets/Editor/ForestSmokeTest.cs) en de [objective-HUD-controle](Assets/Editor/ObjectiveHudValidation.cs) bieden gerichte Play Mode-controles voor deze route en de HUD.

