# Architecture de Scena

## Principes

Scena suit une architecture orientée fonctionnalités et un modèle métier DDD.
Les dossiers décrivent un besoin concret (`Workflows`, `Interventions`,
`AdaptiveTracking`, `Tray`, etc.) plutôt qu’une couche technique générique.

Les règles suivantes sont vérifiées automatiquement :

- une classe ou un type porte une seule responsabilité ;
- les comportements variables sont derrière des contrats et des stratégies ;
- les dépendances concrètes sont injectées au composition root ;
- cinq types de premier niveau au maximum directement dans un dossier ;
- aucun dossier nommé `Application`, `Domain` ou `Infrastructure` ;
- les modèles métier ne dépendent ni de WinUI 3 ni de Win32.

## Assemblage

```mermaid
flowchart LR
    App["App.xaml.cs"] --> Root["ScenaCompositionRoot"]
    Root --> UI["Shell et Workspace WinUI 3"]
    Root --> Features["Tray, Settings, Palette et Interventions"]
    Root --> Execution["WorkflowExecution et AdaptiveTracking"]
    UI --> Workflows["Scena.Workflows"]
    Execution --> Layouts["Scena.Layouts"]
    Execution --> Control["Scena.AgentControl"]
    Features --> Control
    Control --> Pipe["Named pipe JSONL v1"]
    Pipe --> Agent["Scena.Agent Rust"]
    Agent --> Win32["Fenêtres et moniteurs Win32"]
```

`ScenaCompositionRoot` est le point d’assemblage C#. Il associe les interfaces
aux implémentations et construit la fenêtre principale. `bootstrap.rs` remplit
le même rôle côté Rust : codec, répartiteur de commandes, handlers et
adaptateurs Win32 y sont assemblés derrière des ports étroits.

L’interface reste en WinUI 3. Les capacités absentes de WinUI 3 — tray natif,
`RegisterHotKey`, `SetWinEventHook` et positionnement batch — sont isolées dans
des adaptateurs Win32 C# ou Rust. Elles ne remontent pas dans le modèle métier.

## Modèle de workflow

`Workflow` est l’agrégat racine persistant. Il possède une identité stable, un
nom et une collection de rôles. Chaque `WorkflowRole` associe :

- un `ProgramReference` avec cible de lancement et chemin d’exécutable ;
- des critères optionnels de classe Win32 et de fragment de titre ;
- un moniteur logique, un ordre, une orientation et un poids de placement ;
- éventuellement des paramètres d’intervention et un raccourci clavier.

Les identités de programme sont uniques par rôle. Deux rôles peuvent donc
cibler deux fenêtres différentes du même exécutable. Le matching privilégie les
critères précis ; seul un programme capturé depuis une fenêtre observée peut
tolérer un titre devenu obsolète lorsqu'il n'existe qu'un candidat. Un critère
configuré pour une nouvelle instance reste strict.

Le dépôt `JsonWorkflowRepository` sérialise un document versionné dans
`%LOCALAPPDATA%\Scena\workflows.json`. `AtomicFileWorkflowDocumentStore`
remplace le fichier de façon atomique afin d’éviter un document partiellement
écrit. L’interface permet de créer, modifier et supprimer ces agrégats sans
liste d’applications codée en dur.

## Découverte et édition

L’agent produit un snapshot des moniteurs et fenêtres de premier niveau avec
leurs handles, bornes, processus, chemin d’exécutable, classe et titre. La
fonctionnalité `Discovery` transforme ce snapshot en fenêtres sélectionnables.

Un programme peut être ajouté de deux façons :

1. sélectionner une fenêtre déjà observée pour préremplir ses critères ;
2. choisir directement un exécutable `.exe`.

L’éditeur accepte aussi le glisser-déposer. `WorkflowDragDropService` traduit
les données de glissement en actions d’édition : copie d’une fenêtre observée,
déplacement avant un rôle existant ou déplacement en fin de workflow. Les
boutons de déplacement restent disponibles comme alternative clavier.

L’éditeur projette les rôles sur un split linéaire par moniteur. Les orientations
horizontale et verticale acceptent N panneaux. La taille de chaque panneau est
un poids relatif normalisé. Un séparateur déplaçable applique une stratégie de
redimensionnement aux deux panneaux adjacents ; les autres proportions restent
cohérentes et la valeur enregistrée est celle réellement prévisualisée.

La composition actuelle porte des splits linéaires par moniteur. Les arbres de
splits imbriqués et les grilles libres ne font pas partie de ce périmètre.

## Application d’un workflow

```mermaid
sequenceDiagram
    participant UI as WorkflowExecutionViewModel
    participant Resolver as PollingWorkflowWindowResolver
    participant Planner as WorkflowExecutionPlanner
    participant Client as Scena.AgentControl
    participant Agent as Agent Rust
    participant Tracker as AdaptiveLayoutTracker

    UI->>Resolver: résoudre les rôles persistants
    Resolver->>Agent: snapshot
    Resolver->>Resolver: lancer et attendre les programmes absents
    UI->>Planner: projeter moniteurs, poids et bornes
    Planner-->>UI: cibles ordonnées
    UI->>Client: MoveWindowsAsync(cibles)
    Client->>Agent: move_windows (une trame IPC)
    Agent->>Agent: BeginDeferWindowPos / DeferWindowPos
    Agent-->>UI: déplacements appliqués
    UI->>Tracker: suivre les groupes appliqués
```

Les rôles d’intervention sont exclus de l’application persistante. La stratégie
de résolution associe les fenêtres déjà ouvertes, lance les exécutables
manquants puis les recherche pendant une fenêtre d’attente bornée. La stratégie
de moniteurs applique un repli déterministe lorsque la topologie disponible ne
correspond pas au workflow enregistré.

Le déplacement initial de toutes les fenêtres utilise `move_windows`. Une seule
trame IPC transporte le lot et l’agent Rust emploie le positionnement différé
Win32 pour limiter les scintillements et les états intermédiaires.

## Redimensionnement natif partagé

Après l’application, `AdaptiveLayoutTracker` reconstruit les groupes contigus à
partir des cibles réellement déplacées. `WinEventWindowLocationEventSource`
observe `EVENT_OBJECT_LOCATIONCHANGE` uniquement pour les handles suivis.

Lorsqu’un utilisateur redimensionne une fenêtre suivie :

1. `SharedDividerResizeStrategy` identifie le séparateur partagé concerné ;
2. elle calcule les nouvelles bornes des voisins en conservant le groupe ;
3. `DeferWindowBatchPositioner` applique le plan en un lot natif ;
4. le tracker ignore ses propres événements de repositionnement pour éviter une
   boucle de rétroaction.

Ce mécanisme fonctionne sur le bureau réel après `Appliquer`, indépendamment du
séparateur de prévisualisation WinUI 3.

## Interventions et raccourcis

Une intervention est un rôle temporaire et configurable, pas une intégration
spécifique à Teams. `Win32GlobalHotkeyRegistry` enregistre le raccourci choisi
pour chaque intervention du workflow actif. Le registre reste fonctionnel
lorsque la fenêtre principale est cachée dans le tray.

Au premier déclenchement, `InterventionController` :

- active une fenêtre correspondante déjà ouverte, ou lance son programme et
  attend son apparition ;
- mémorise le handle précédemment actif ;
- ajoute l’intervention à une pile imbriquable.

Un second déclenchement masque la fenêtre sans la fermer et restaure le focus
précédent. À la sortie normale de Scena, toutes les interventions encore
masquées sont restaurées au mieux afin de ne laisser aucune application
utilisateur invisible.

## Palette, paramètres et cycle de vie

La palette fournit un index commun des workflows, interventions et fenêtres
observées. Elle peut être fermée explicitement ou par clic sur son arrière-plan.
Son exécution ne contient aucune inférence ou IA.

`SettingsViewModel` pilote actuellement l’inscription au démarrage dans
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. La logique du registre est
encapsulée derrière `IStartupRegistration`.

La fermeture native de la fenêtre ne termine pas Scena : `TrayLifecycle` la
cache et maintient l’agent, les hooks et les raccourcis. Le menu natif permet de
la rouvrir ou de quitter. La sortie restaure les interventions, arrête la
session IPC, termine l’arbre des processus agent possédés par cette instance,
puis ferme l’UI. Les processus utilisateur orchestrés ne font pas partie de cet
arbre et sont conservés.

## Agent et protocole

Le named pipe local `scena.agent.v1` utilise des enveloppes JSONL avec nom et
version de protocole, identifiant de requête et payload typé. Chaque échange a
un délai maximal côté client. Les commandes actuellement exposées sont :

- `health` ;
- `snapshot` ;
- `activate_window` ;
- `hide_window` ;
- `move_window` ;
- `move_windows`.

L’agent active le mode DPI Per-Monitor-V2 avant d’ouvrir le serveur IPC. Les
coordonnées de fenêtres et zones de travail restent ainsi cohérentes sur une
configuration multi-écrans à facteurs d’échelle différents. Avant un
déplacement, les fenêtres réduites ou agrandies sont restaurées sans animation
d’activation inutile.

## Performance et déterminisme

- aucune IA dans le chemin critique ;
- raccourcis globaux résolus depuis des tables en mémoire ;
- agent Rust persistant, sans redémarrage par commande ;
- connexion IPC réutilisée et échanges bornés par timeout ;
- lot unique pour l’application initiale d’un workflow ;
- lots Win32 différés pour le suivi d’un redimensionnement ;
- fenêtres d’intervention masquées plutôt que relancées ;
- absence d’animations fonctionnelles obligatoires ;
- interface de configuration séparable du moteur résident.

## Validation

Les tests .NET sont répartis entre le modèle et les fonctionnalités Desktop.
Les tests Rust couvrent le codec, le dispatch, les commandes et les adaptateurs.
Les conventions de dossiers sont testées sur les sources C# et Rust.

Le harnais `tests/Scena.UiSmoke/Run-UiSmoke.ps1` complète ces tests sur un
bureau Windows interactif. Il utilise le véritable exécutable non-packagé et
Windows UI Automation pour valider les principaux parcours visuels ainsi que le
cycle close-to-tray / quit. Il protège l’état utilisateur en sauvegardant et
restaurant le fichier de workflows et la valeur de démarrage Windows.
