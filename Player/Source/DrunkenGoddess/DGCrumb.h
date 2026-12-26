// Short notes in Android's own log ("Reflux") and in files/reflux_notes.txt (the run before: reflux_notes.last.txt), which also work in the finished app, where Unreal's log is left out. After a crash the next start
// copies them into the report in the Downloads folder (DrunkenGoddess_UPL.xml, refluxReport). On the Mac they go to Unreal's log.
#pragma once
#include "CoreMinimal.h"
void DGCrumb(const FString& Text);
/** The experimental OpenGL choice (test menu > Picture; Android only, used from the next start). A file in the app's files folder, read before the graphics start:
    if OpenGL does not draw its first second of pictures, the next start goes back to Vulkan by itself. */
bool DGOpenGLChosen();
void DGChooseOpenGL(bool bOn);
/** Frame pacing (Swappy, Google's library that hands finished pictures to the screen) switched off in the test menu > Picture (Android only, from the next start):
    for phones whose driver crashes there. A file in the app's files folder, read before the graphics start. */
bool DGSwappyOff();
void DGSetSwappyOff(bool bOff);
/** Android: the same report as after a crash, with this run's notes, saved now as Downloads/RefluxPlayer-report.txt (test menu). */
void DGReportNow();
