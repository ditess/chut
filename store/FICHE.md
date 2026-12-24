# Fiche du Microsoft Store, à recopier dans l'Espace partenaires

## Propriétés
- **Catégorie :** Utilitaires et outils
- **Politique de confidentialité :** https://github.com/ditess/chut/blob/main/CONFIDENTIALITE.md
- **Site web :** https://github.com/ditess/chut
- **Contact d'assistance :** https://github.com/ditess/chut/issues (évite ton e-mail perso, il serait public)
- **Prix :** gratuit. **Marchés :** tous. **Langue :** français seulement.

## Nom
Chut
*(s'il est déjà pris : « Chut Micro », puis « Chut par ditess »)*

## Description
Chut a besoin de l'application Discord pour Windows. Il ne fonctionne pas avec Discord ouvert dans un navigateur.

Tu dictes un message à une IA ou à ton navigateur pendant que tu es en vocal, et tout le monde t'entend ? Chut coupe ton micro Discord tout seul dès qu'une autre appli t'écoute, puis le rouvre quand tu as fini. Tu n'as rien à faire.

• Couper ton micro, ou ton micro et le son de Discord : c'est toi qui choisis.
• Marche avec les applis qui ouvrent le micro pour dicter. Les jeux, les enregistreurs et les applis d'appel sont ignorés.
• Pour chaque appli, choisis : Automatique, Toujours ou Jamais.
• Une petite pastille te dit quand Discord est coupé, et quand il est rouvert.
• Léger : il attend près de l'horloge sans te déranger.

Au premier lancement, un guide t'aide à ajouter un raccourci dans Discord. Quatre étapes, une seule fois.

Vie privée : Chut n'écoute et n'enregistre jamais ta voix. Il demande seulement à Windows quelles applis utilisent un micro, et ne se connecte pas à Internet.

Bon à savoir : Chut simule l'appui sur une touche du clavier (F24). Par prudence, quitte-le avant de lancer un jeu protégé par un anti-triche.

Chut est un projet indépendant, sans lien avec Discord Inc.

## Nouveautés de cette version
Première version sur le Microsoft Store.

## Fonctionnalités (une par ligne)
Coupe ton micro Discord tout seul quand tu dictes
Micro seul, ou micro et son de Discord
Un choix par appli
Une pastille qui te dit si on t'entend
Ne se connecte pas à Internet

## Mots-clés (sept au maximum)
micro
muet
dictée
vocal
saisie vocale
couper le micro
raccourci

## Images
- **Captures :** 1-discord-t-entend.png, 2-discord-coupe.png, 3-tes-applis.png, 4-reglages.png (1500 × 960)
- **Logo 1:1 :** logo-1080.png
- **Affiche 2:3 :** affiche-1440x2160.png

Légendes des captures :
1. Discord t'entend : tout est normal.
2. Tu dictes : Discord est coupé.
3. Choisis quelles applis coupent Discord.
4. Tout se règle en un clic.

## Pourquoi « runFullTrust » (question posée à l'envoi)
Chut is a classic desktop (WPF) app. It needs full trust to: (1) list which apps are currently using a microphone through the Windows Core Audio session API, without ever opening the microphone; (2) press and hold one key (F24) with SendInput, which the user has bound to Discord's own "Push to Mute" action; (3) read, never click, the state of Discord's microphone button through UI Automation, to confirm the mute worked; (4) optionally mute Discord's own output in the Windows volume mixer, only if the user chooses this option.

## Notes pour la certification
Chut needs the free Discord desktop app and a Discord account of your own. No account is needed for Chut itself. The interface is in French.

Quick test without Discord: start Chut from the Start menu. The window opens. "Applis" lists apps that used the microphone, "Réglages" shows the settings, the yellow button pauses Chut, and closing the window leaves an icon near the clock (right-click, "Quitter" to exit).

Full test with Discord:
1. In Discord: User Settings > Keybinds > Add a Keybind, action "Push to Mute". Click "Record Keybind". Chut's guide ("Régler Discord", step 3) presses F24 for you.
2. Close Discord's settings: Discord ignores all keybinds while they are open.
3. Join any voice channel, alone is fine, with the microphone open.
4. Open Windows Sound Recorder and start recording. Within a second, Discord's microphone turns red and Chut shows "Discord coupé".
5. Stop recording: Discord's microphone opens again.

Chut starts with Windows through a declared startupTask, which the user can turn off in Windows Settings. It makes no network connection. It never records audio.

## Classification par âge (questionnaire IARC)
Type : utilitaire. Réponds « non » à tout : violence, peur, sexualité, langage, drogues, jeux d'argent, achats, partage de position. Pour « les utilisateurs peuvent-ils échanger entre eux dans l'application ? » : non, le bouton Discord ouvre seulement un lien dans le navigateur.

## Si on te demande si tu es un « commerçant » (règle européenne)
Chut est gratuit et sans publicité : en principe, tu es « non-commerçant ». C'est à toi de le déclarer. Un commerçant voit son adresse affichée publiquement.
