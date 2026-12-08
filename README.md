# TeamsAwake (version barre des tâches)

Petite app Windows qui **empêche la mise en veille** et **garde ton statut Teams au vert**,
pilotable depuis une icône près de l'horloge.

## Ce que ça fait, quand c'est ACTIF
- Empêche la **veille système** et l'**extinction de l'écran** (`SetThreadExecutionState`).
- Toutes les 25 s, envoie au niveau système un micro-déplacement de souris (1 px aller-retour,
  imperceptible) et une touche neutre **F15** (n'écrit rien), ce qui **réinitialise le minuteur
  d'inactivité Windows** → Teams ne passe pas en « Absent ».

Quand c'est ARRÊTÉ, Windows reprend immédiatement sa gestion d'énergie normale.

## Utilisation
Au lancement, une **icône ronde** apparaît près de l'horloge :
- **Grise** = arrêté
- **Verte** = en cours

**Double-clic** sur l'icône, ou **clic droit** pour le menu :
- **Démarrer / Arrêter**
- **Micro-déplacement souris** (case à décocher pour n'envoyer que F15)
- **Activer le journal (log)** (désactivé par défaut : aucun fichier n'est créé sur le PC)
- **État** (en cours / arrêté)
- **Ouvrir les logs**
- **Quitter**

Il n'y a pas de fenêtre console : c'est voulu. Tout passe par l'icône.

## Logs
Désactivés par défaut : **aucun fichier ni dossier n'est créé** sur le PC.
Si tu coches « Activer le journal (log) » dans le menu, les événements sont écrits dans :
```
%LOCALAPPDATA%\TeamsAwake\log.txt
```
(accessible via « Ouvrir les logs »). Le réglage n'est pas mémorisé : au prochain lancement,
le journal est de nouveau désactivé.

## Compiler
Cette version « Lite » cible **.NET Framework 4.8**, préinstallé sur Windows 10 (1903+) et
Windows 11 : rien à installer pour l'exécuter, et l'exécutable est minuscule (quelques dizaines de Ko).

Prérequis pour compiler (sous Windows) : .NET SDK 8.0+ (https://dotnet.microsoft.com/download).

Dans le dossier du projet :
```
dotnet build -c Release
```
L'exécutable :
```
bin\Release\net48\TeamsAwake.exe
```
**Seul `TeamsAwake.exe` est nécessaire** (le fichier `TeamsAwake.exe.config` à côté est facultatif).
Lancement manuel uniquement (aucun démarrage automatique avec Windows).

## Partager avec d'autres utilisateurs
1. Mets `TeamsAwake.exe` dans un zip et envoie-le.
2. **Avant d'extraire**, fais un clic droit sur le zip → *Propriétés* → coche **Débloquer** → *OK*.
   Sinon Windows affiche « Windows a protégé votre PC » au premier lancement : clique alors sur
   *Informations complémentaires* puis *Exécuter quand même*.
3. **Extrais** le zip (ne lance pas l'exe depuis l'aperçu du zip), puis double-clique sur `TeamsAwake.exe`.

L'exécutable n'étant pas signé, certains antivirus peuvent le signaler : c'est typique des
programmes qui simulent souris et clavier.

## Remarques
- Le log ne contient que les changements d'état et les erreurs (pas une ligne par tick).
- Une seule instance peut tourner à la fois.
- Si après quelques minutes Teams passe quand même en « Absent », dis-le moi :
  on peut renforcer (intervalle plus court).
