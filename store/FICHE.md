# Fiche du Microsoft Store, à recopier dans l'Espace partenaires

## Propriétés
- **Catégorie :** Utilitaires et outils
- **Politique de confidentialité :** https://github.com/ditess/chut/blob/main/CONFIDENTIALITE.md
- **Site web :** https://github.com/ditess/chut
- **Contact d'assistance :** https://github.com/ditess/chut/issues (évite ton e-mail perso, il serait public)
- **Prix :** gratuit. **Marchés :** tous. **Langue :** français seulement.

## Nom
Chut Micro *(« Chut » était déjà pris)*

## Description
Nécessite l'application Discord pour Windows (pas Discord dans un navigateur).

Tu dictes un message à une IA pendant que tu es en vocal, et tout le salon t'entend. Tu cherches le bouton micro, tu l'oublies une fois sur deux, et tu restes muet dix minutes sans le savoir.

Chut s'en occupe. Dès qu'une autre appli écoute ta voix, il coupe ton micro Discord. Dès que tu as fini, il le rouvre. Tu ne touches à rien.


CE QUE TU CHOISIS

• Micro seul : on ne t'entend plus, mais toi tu entends toujours tes amis.
• Micro et casque : leur son se coupe aussi, le temps de dicter.
• Appli par appli : Automatique, Toujours ou Jamais.


CE QUE TU VOIS

• Un ruban coloré qui ondule quand Discord t'entend, et qui s'éteint quand tu es coupé.
• Une petite pastille en haut de l'écran, pour savoir d'un coup d'œil si on t'entend.
• Tes dictées de la dernière heure, d'un seul regard.


MARCHE AVEC

Les applis qui ouvrent ton micro pour dicter : assistants IA, saisie vocale, sites dans ton navigateur. Les jeux, les enregistreurs et les applis d'appel sont ignorés d'office, pour ne pas te couper toute une partie.


PRÊT EN UN CLIC

Au premier lancement, clique sur « J'accepte » : Chut ajoute son raccourci dans Discord à ta place. Tu préfères le faire toi-même ? Un guide te montre où cliquer. C'est à faire une seule fois.


TA VOIX RESTE À TOI

Chut n'écoute et n'enregistre jamais rien. Il demande seulement à Windows quelles applis utilisent un micro. Il ne se connecte pas à Internet, n'affiche pas de publicité et ne lit pas tes messages.


BON À SAVOIR

• Chut simule l'appui sur une touche du clavier (F24). Par prudence, quitte-le avant de lancer un jeu protégé par un anti-triche.
• L'interface est en français.
• Chut est un projet indépendant, sans lien avec Discord Inc.

## Description courte
Coupe ton micro Discord tout seul pendant que tu dictes dans une autre appli, puis le rouvre.

## Nouveautés de cette version
Première version sur le Microsoft Store.

## Fonctionnalités (une par ligne)
Coupe ton micro Discord dès qu'une autre appli t'écoute
Le rouvre tout seul quand tu as fini
Micro seul, ou micro et casque
Un choix par appli : Automatique, Toujours ou Jamais
Une pastille pour savoir si on t'entend
N'enregistre rien et ne se connecte pas à Internet

## Mots-clés (sept au maximum)
micro
muet
dictée
vocal
saisie vocale
couper le micro
raccourci

## Images, dans cet ordre (2560 × 1440)
1. 1-discord-se-tait.png : Tu dictes, Discord se tait.
2. 2-il-se-rouvre.png : Tu finis, il se rouvre.
3. 3-micro-ou-casque.png : Micro seul, ou casque aussi.
4. 4-appli-par-appli.png : Tu décides appli par appli.
5. 5-un-guide.png : Réglé en quatre étapes.
6. 6-rien-n-est-enregistre.png : Ta voix reste à toi.

Logo 1:1 : logo-1080.png. Affiche 2:3 : affiche-1440x2160.png.

## Pourquoi « runFullTrust » (question posée à l'envoi, 500 caractères au plus)
Classic desktop (WPF) app. Full trust is needed to: (1) list which apps use a microphone via the Core Audio session API, never opening it; (2) hold one key (F24) with SendInput, bound to Discord's "Push to Mute"; (3) read Discord's microphone button through UI Automation, to confirm the mute, and, only after the user clicks "J'accepte", add that one keybind in Discord's Keybinds page; (4) mute Discord's output in the Windows mixer, only if the user picks this option.

## Notes pour la certification
Chut needs the free Discord desktop app and a Discord account of your own. No account is needed for Chut itself. The interface is in French.

Quick test without Discord: start Chut from the Start menu. The window opens. "Applis" lists apps that used the microphone, "Réglages" shows the settings, the yellow button pauses Chut, and closing the window leaves an icon near the clock (right-click, "Quitter" to exit).

Full test with Discord:
1. Start the Discord desktop app and sign in. In Chut, click "Régler Discord", then "J'accepte, règle-le": Chut opens Discord's Keybinds page, adds "Push to Mute" on F24 and closes the page. Do not touch anything for a few seconds. To do it by hand instead, click "Je préfère le faire moi-même".
2. Make sure Discord's settings are closed: Discord ignores all keybinds while they are open.
3. Join any voice channel, alone is fine, with the microphone open.
4. Open Windows Sound Recorder and start recording. Within a second, Discord's microphone turns red and Chut shows "Discord coupé".
5. Stop recording: Discord's microphone opens again.

Chut starts with Windows through a declared startupTask, which the user can turn off in Windows Settings. It makes no network connection. It never records audio.

## Classification par âge (questionnaire IARC)
Type : utilitaire. Réponds « non » à tout : violence, peur, sexualité, langage, drogues, jeux d'argent, achats, partage de position. Pour « les utilisateurs peuvent-ils échanger entre eux dans l'application ? » : non, le bouton Discord ouvre seulement un lien dans le navigateur.

## Si on te demande si tu es un « commerçant » (règle européenne)
Chut est gratuit et sans publicité : en principe, tu es « non-commerçant ». C'est à toi de le déclarer. Un commerçant voit son adresse affichée publiquement.
