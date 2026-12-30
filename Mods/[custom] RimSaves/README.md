<p align="center">
    <img src="https://i.imgur.com/GXnUlck.png" alt="RimSaves" />
</p>

<p align="center">
	<a href="https://github.com/aRandomKiwi/RimThemes/releases">
		<img src="https://img.shields.io/badge/release-NX rev27-4BC51D.svg?style=flat" alt="NX rev27" />
    </a>
	<img src="https://img.shields.io/github/downloads-pre/aRandomKiwi/RimThemes/total.svg?style=popout-square&color=green" alt="Github Total Downloads" />
	<a href="https://steamcommunity.com/sharedfiles/filedetails/?id=1713367505">
		<img src="https://img.shields.io/badge/RimWorld-1.6-purple.svg?longCache=true&style=plastic)" alt="Compatible Rimworld 1.6" />
    </a>
	<a href="https://steamcommunity.com/sharedfiles/filedetails/?id=1713367505">
		<img src="https://img.shields.io/badge/documentation-%F0%9F%94%8D-blue?style=flat" />
</p>
<p align="center">
    <a href="https://ko-fi.com/arandomkiwi">
        <img src="https://i.imgur.com/j6rtAY1.png" alt="RimSaves" />
    </a>
</p>

# RimSaves
Save menu improvements and quicksaves system.

Quickly access the desired save thanks to previews (image and meta data).

No more mess with your multiple colonies saves, autosaves overwrites,... now simply organize your saves into folders with RimSaves.

## Features

* Saves previews (map screenshot + meta data (size, scenario, last events, time, storyteller,...))
* Quickly access to your saves folder
* Create, Rename, Delete folders (no subfolders to stay simple)
* Put saves into folder
* Select multiple saves to delete/move
* Autosaves created to the current selected folder, so no more autosave overwrite between colonies in different folders
* Duplicate, Rename saves
* Mass saves removing (remove the parent folder)
* Quicksave/Quickload (CTRL+HOME to quicksave and CTRL+END to quickload or F5/F9 (see mod's settings) but you need to release the F5 and F9 key binding in RimWorld's key settings to avoid conflicts )
* Sort your saves by date, name, size

## Changelog (1.7 Continue)

### 2026-12-08: Save list layout options
Requested by a player: the row buttons covered the time after the date, so the time could not be read.

* New "Save list layout" section in Mod Settings
  * Save window width (1,036–2,560 px) and height (700–1,600 px), capped to your screen size
  * Date/version column width (94–240 px). The default is now 120 px (it was a fixed 94 px), so the full date and time fit
  * Show or hide the Load/Save, Delete and Move buttons on each row
  * "Compact rows": hide all row buttons at once
  * "Reset layout to defaults" button
* New quick toggle button next to the search bar to show or hide the row buttons
* Hidden actions stay in each row's "..." menu, so you can still use them
* Save names now use the available column width instead of a fixed 240 px
* Only the 1.7 build changed. Older game versions keep the previous behavior
* English and Traditional Chinese text added. Other languages show the English text for now

## Important

The folder selected in the save/load menu define where the autosaves will be created, so if for example during the game you open the load menu just for looking other folders content, dont forget to rechange to the folder you want your autosaves to be created before close.

## FAQ

***RimSaves is enabled but dont work (nothing changed)***
*This is often due to a mod above rimsaves (in the list of mods) that generate conflicts. You can try to solve it by move RImWorld just after the Core or HugsLib mod in the mod list.*

***I have no preview data on my saves ?***
*You need to load your save at least one time to display preview data.*

***Does it work well with Steam Cloud?***
*Yes it work well, folders are available across Steam Cloud as they are encoded into save name.*

***What is the "Default" folder ?***
*It's the default folder where all saves not affected to an folder stay, it cannot be renamed, and the "delete" operation on it just empty it.*

***Sometimes autosaves are not stored on my save's folder***
*Please read the "Important" section*

***Is this save compatible (-_-")?***
*Obviously yes, it's related only to RimWorld's interface, but as i saw this question on RimThemes...*

***Can this mod be removed without issues on saves ?***
*Yes, but it's yet advised to move all your saves to the "Default" folder before removing it to avoid "weird" text prefix on your saves.*

***RimSaves dont show when i open the save/load menu***
*It can be related to your mod order, please put RimSaves just before HugsLib and test if it works.*

***Whenever I use the keyboard shortcut to quick save (CTRL-HOME) it allows all objects I've disallowed. Or there is other weird action done, Is there a way to stop this from happening?***
*This mod dont mess with the allow/deny selector, must come from your current keyboard shortcut settings which conflict with this one. So just check your keyboard settings to see if the CTRL-HOME shortcut is not already used by another mod.*

## Contributors

* [Proxyer](https://steamcommunity.com/profiles/76561198257945076) : Japanese translation
* [dodther](https://steamcommunity.com/id/dodther) and [Sensitivesouris](https://steamcommunity.com/id/sensitivesouris) : Russian translation
* [phlux](https://github.com/thephluxer) : German translation