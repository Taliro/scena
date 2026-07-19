# Scena

Scena est un orchestrateur de fenêtres pour Windows. L’utilisateur compose ses
propres workflows, associe des programmes à des rôles, choisit leur écran et
leur place, puis restaure l’ensemble en une commande. L’interface est écrite en
WinUI 3 ; les opérations Win32 à faible latence sont déléguées à un agent Rust.

## Fonctionnalités disponibles

- création, modification, sélection et suppression de workflows ;
- ajout d’un programme depuis une fenêtre actuellement observée ou depuis un
  exécutable `.exe` choisi par l’utilisateur ;
- glisser-déposer d’une fenêtre observée dans le workflow et réorganisation
  directe des applications déjà ajoutées ;
- identification d’une fenêtre par exécutable, classe Win32 et fragment de
  titre, y compris lorsque plusieurs fenêtres utilisent le même programme ;
- persistance JSON versionnée et écriture atomique dans
  `%LOCALAPPDATA%\Scena\workflows.json` ;
- disposition par moniteur, horizontale ou verticale, avec un nombre quelconque
  de panneaux et une taille relative configurable pour chaque rôle ;
- redimensionnement des panneaux adjacents par séparateur dans l’éditeur ;
- application d’un workflow en une seule commande IPC batch, avec lancement et
  attente des programmes manquants ;
- suivi natif du layout appliqué : déplacer un séparateur entre deux fenêtres
  adapte les fenêtres voisines comme un groupe partagé ;
- interventions ponctuelles pour n’importe quel programme, avec raccourci
  global personnalisable, pile de retour, masquage instantané et restauration
  du focus précédent ;
- palette unifiée (`Ctrl+Espace`) pour rechercher les workflows,
  interventions et fenêtres ;
- fermeture de la palette par clic sur son arrière-plan ;
- paramètres fonctionnels, dont le démarrage avec Windows ;
- fermeture de la fenêtre principale vers la zone de notification ;
- commandes natives `Ouvrir Scena` et `Quitter Scena` depuis la zone de
  notification ;
- interface internationalisée en anglais, français et chinois simplifié,
  sélectionnée automatiquement depuis la langue d’affichage de Windows ;
- arrêt de tous les processus Rust possédés par l’instance lors de la sortie.

`Quitter Scena` restaure d’abord les interventions masquées, puis termine
l’interface et ses agents Rust. Les applications utilisateur lancées ou rangées
par un workflow ne sont jamais tuées par Scena.

## Langues

Scena utilise le français pour les cultures `fr-*`, le chinois simplifié pour
`zh-Hans`, `zh-CN`, `zh-SG` et `zh-MY`, et l’anglais dans tous les autres cas.
Le choix suit la langue d’interface de Windows au démarrage de l’application.

## Pile technique

- **WinUI 3 / .NET 10** : interface, édition, composition et paramètres ;
- **C# + Win32** : tray, raccourcis globaux, hooks de déplacement et suivi des
  séparateurs natifs ;
- **Rust + Win32** : inventaire des fenêtres et moniteurs, activation, masquage
  et déplacement ;
- **named pipe JSONL v1** : communication locale entre l’interface et l’agent ;
- **Microsoft.Extensions.DependencyInjection** : assemblage des composants.

WinUI 3 porte donc toute l’interface, mais ne suffit pas à lui seul pour le tray,
les raccourcis système et les hooks de fenêtres. Ces intégrations utilisent
Win32 derrière des contrats injectés. Ce choix conserve une UI moderne sans
imposer à WinUI 3 des responsabilités qu’il n’expose pas nativement.

## Prérequis

- Windows 10 version 2004 ou ultérieure ;
- SDK .NET 10 ;
- Rust 1.85 ou ultérieur ;
- Windows SDK 10.0.26100 ;
- toolchain MSVC x64.

## Compiler et démarrer

```powershell
dotnet restore Scena.slnx --configfile NuGet.Config --runtime win-x64
dotnet build Scena.slnx --configuration Debug --no-restore -p:Platform=x64
src\Scena.Desktop\bin\x64\Debug\net10.0-windows10.0.26100.0\win-x64\Scena.exe
```

La compilation de `Scena.Desktop` compile également `Scena.Agent` avec Cargo et
copie `scena-agent.exe` à côté de l’exécutable WinUI 3. Le déploiement est
non-packagé et autonome pour Windows App SDK.

## Construire l'installeur

L'installeur Windows est produit avec Inno Setup 6.3 ou 7. Il publie Scena en
mode autonome x64, embarque l'agent Rust, crée les entrées du menu Démarrer et
de désinstallation, puis propose en option un raccourci sur le Bureau.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-installer.ps1 -Version 0.1.0
```

Le résultat est écrit dans
`artifacts\installer\Scena-Setup-0.1.0-win-x64.exe`. Définissez `ISCC_PATH` si
le compilateur Inno Setup n'est pas installé dans son dossier standard. Pour
ne générer que le dossier publiable, ajoutez `-PublishOnly`.

Une mise à jour ou une désinstallation arrête `Scena.exe` et son agent
avant de remplacer les fichiers. La désinstallation retire la valeur
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\Scena` ainsi que les
raccourcis Scena des dossiers Startup utilisateur et commun. Les workspaces de
`%LOCALAPPDATA%\Scena` restent conservés.

### Publication GitHub

Le workflow `.github/workflows/release.yml` s'exécute uniquement lorsqu'un tag
est poussé. Les tags acceptés suivent le format `v1.2.3` ou `1.2.3` :

```powershell
git tag v0.1.0
git push origin v0.1.0
```

L'action construit et teste Scena sur Windows, crée la Release GitHub si elle
n'existe pas, puis y dépose le setup x64 et son fichier SHA-256.

## Vérifications automatisées

```powershell
dotnet test Scena.slnx --configuration Debug --no-restore -p:Platform=x64
dotnet format Scena.slnx --verify-no-changes --no-restore

Push-Location src\Scena.Agent
cargo fmt --check
cargo clippy --locked --all-targets -- -D warnings
cargo test --locked
Pop-Location
```

Les tests .NET couvrent les agrégats, la persistance, les stratégies de layout,
le protocole IPC, l’exécution des workflows, les interventions et le suivi
adaptatif. Ils vérifient aussi les conventions structurelles : cinq types de
premier niveau maximum par dossier et absence des dossiers génériques
`Application`, `Domain` et `Infrastructure`.

## Test UI complet

Le smoke test pilote le véritable exécutable WinUI 3 via Windows UI Automation.
Il nécessite une session Windows interactive et déverrouillée.

```powershell
dotnet build src\Scena.Desktop\Scena.Desktop.csproj --configuration Debug --no-restore -p:Platform=x64
powershell -NoProfile -ExecutionPolicy Bypass -File tests\Scena.UiSmoke\Run-UiSmoke.ps1
```

Le script contrôle notamment le logo et la fenêtre native, les paramètres,
l’éditeur de workflow, le séparateur adaptatif, l’ajout d’un exécutable, la
palette, la fermeture vers le tray et l’arrêt des agents possédés. Il sauvegarde
et restaure le JSON utilisateur ainsi que la valeur de démarrage Windows. Il
refuse de s’exécuter si une instance de Scena ou de son agent existe déjà.

Un chemin explicite peut être fourni avec
`-ExecutablePath <chemin-vers-Scena.exe>`. L’option `-SkipTrayQuit` est
réservée aux sessions distantes qui ne permettent pas d’automatiser le menu
natif de la zone de notification.

## Modules

| Module | Responsabilité |
|---|---|
| `Scena.Workflows` | Agrégat workflow, programmes, critères, placements, interventions et persistance JSON |
| `Scena.Layouts` | Géométrie normalisée et stratégies de split proportionnel |
| `Scena.Scenes` | Identifiants et primitives de rôles réutilisés par le moteur de layout |
| `Scena.Agent` | Adaptateurs Win32 et serveur IPC natif Rust |
| `Scena.AgentControl` | Client IPC typé, session et supervision du processus agent |
| `Scena.Desktop` | UI WinUI 3 et fonctionnalités orientées usage assemblées au composition root |
| `Scena.Core.Tests` | Tests métier, IPC et conventions structurelles |
| `Scena.Desktop.Tests` | Tests des fonctionnalités Desktop sans ouvrir l’interface |
| `Scena.UiSmoke` | Validation bout en bout sur un bureau Windows interactif |

Les décisions et les flux d’exécution sont détaillés dans
[`docs/architecture.md`](docs/architecture.md).
