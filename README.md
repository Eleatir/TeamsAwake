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
- **État** (en cours / arrêté)
- **Ouvrir les logs**
- **Quitter**

Il n'y a pas de fenêtre console : c'est voulu. Tout passe par l'icône.

## Logs
Fichier texte dans :
```
%LOCALAPPDATA%\TeamsAwake\log.txt
```
(accessible directement via « Ouvrir les logs » dans le menu).

## Compiler l'exécutable autonome
Prérequis : .NET SDK 8.0+ (https://dotnet.microsoft.com/download).

Dans le dossier du projet :
```
dotnet publish -c Release
```
L'exécutable autonome (single-file, sans dépendance à installer) :
```
bin\Release\net8.0-windows\win-x64\publish\TeamsAwake.exe
```
Copie-le où tu veux et double-clique dessus. Lancement manuel uniquement
(aucun démarrage automatique avec Windows).

## Remarques
- Le log ne contient que les changements d'état et les erreurs (pas une ligne par tick).
- Une seule instance peut tourner à la fois.
- Si après quelques minutes Teams passe quand même en « Absent », dis-le moi :
  on peut renforcer (intervalle plus court).
