@echo off
rem Publish per chi crea skin: come publish.cmd ma con editor skin, skin browser e Pet (simbolo EDITOR_BUILD).
rem Stesse opzioni di publish.cmd (small, sign).
set "MEOWLY_INCLUDE_EDITOR=1"
call "%~dp0publish.cmd" %*
