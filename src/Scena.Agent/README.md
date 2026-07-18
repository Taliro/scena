# Scena Agent

Scena Agent est le processus Rust resident charge des operations Windows a
faible latence. L'interface WinUI 3 lui parle par le named pipe local
\\.\pipe\scena.agent.v1.

## Contrat IPC v1

Chaque message est un objet JSON UTF-8 termine par un saut de ligne. Une trame
est limitee a 1 Mio.

Requete de sante :

~~~json
{"protocol":"scena.agent","version":1,"request_id":"demo-1","command":{"type":"health"}}
~~~

Requete de capture :

~~~json
{"protocol":"scena.agent","version":1,"request_id":"demo-2","command":{"type":"snapshot"}}
~~~

Activation d'une fenêtre capturée :

~~~json
{"protocol":"scena.agent","version":1,"request_id":"demo-3","command":{"type":"activate_window","handle":"0x2A"}}
~~~

Le payload `activated` retourne aussi `previous_handle` lorsque Windows expose
une fenetre au premier plan avant l'activation.

Deplacement et redimensionnement directs, sans animation :

~~~json
{"protocol":"scena.agent","version":1,"request_id":"demo-4","command":{"type":"move_window","handle":"0x2A","bounds":{"left":10,"top":20,"width":800,"height":600}}}
~~~

Masquage d'une fenetre chargee :

~~~json
{"protocol":"scena.agent","version":1,"request_id":"demo-5","command":{"type":"hide_window","handle":"0x2A"}}
~~~

Une reponse reprend request_id et contient soit status ok avec payload, soit
status error avec un code stable et un message.

Le snapshot contient la topologie courante des moniteurs (coordonnees, zone de
travail, peripherique et moniteur principal) ainsi que les fenetres de premier
niveau visibles ayant un titre. Chaque fenetre expose son handle, PID, chemin
d'executable, classe Win32 et geometrie. Le catalogue est expose derriere le
trait WindowCatalog afin d'ajouter d'autres strategies sans modifier les
commandes.

## Organisation

- bootstrap assemble les composants et leurs dependances ;
- catalog porte le contrat de capture et la strategie Win32 ;
- commands contient un handler par commande ;
- control separe activation, mouvement et visibilite par ports specialises ;
- protocol definit le contrat versionne et le codec JSONL ;
- ipc isole le transport named pipe du traitement fonctionnel.

Le binaire reste volontairement un executable console pour le premier
increment. Il pourra devenir un executable Windows sans console une fois le
cycle de diagnostic et d'installation defini.

## Validation

Depuis ce dossier :

~~~powershell
cargo fmt -- --check
cargo check --offline
cargo test --offline
~~~
