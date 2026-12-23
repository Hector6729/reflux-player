#include "DGCrumb.h"
#include "DGAssets.h"
#include "Containers/Ticker.h"
#include "DynamicRHI.h"
#include "HAL/IConsoleManager.h"
#include "HAL/PlatformMemory.h"
#include "Interfaces/IPluginManager.h"
#include "Misc/CoreDelegates.h"
#include "RHIGlobals.h"
#if PLATFORM_ANDROID
#include <android/log.h>
#include <cstdio>
#include <cstdlib>
#include <string>
#include <ctime>
#include <unistd.h>
#endif

void DGCrumb(const FString& T)
{
#if PLATFORM_ANDROID
	__android_log_write(ANDROID_LOG_INFO, "Reflux", TCHAR_TO_UTF8(*T));
	// Also in a file of our own: on some phones the video hardware fills Android's log within seconds, and our lines are gone before the crash. Opened and closed for each line, so a crash loses nothing.
	if (const char* P = getenv("REFLUX_NOTES")) if (FILE* F = fopen(P, "a"))
	{
		char At[32]; const time_t Now = time(nullptr); tm L; localtime_r(&Now, &L); strftime(At, sizeof At, "%m-%d %H:%M:%S ", &L); fputs(At, F); fputs(TCHAR_TO_UTF8(*T), F); fputc('\n', F); fclose(F);
	}
#else
	UE_LOG(LogTemp, Display, TEXT("DG: note: %s"), *T);
#endif
}
#if PLATFORM_ANDROID
static std::string FilesFile(const char* Name) { const char* P = getenv("REFLUX_NOTES"); if (!P) return std::string(); std::string D(P); const size_t S = D.rfind('/'); return S == std::string::npos ? std::string() : D.substr(0, S + 1) + Name; }
static bool Has(const std::string& F) { return !F.empty() && access(F.c_str(), F_OK) == 0; }
static void Touch(const std::string& F) { if (FILE* H = F.empty() ? nullptr : fopen(F.c_str(), "w")) fclose(H); }
#endif
bool DGOpenGLChosen()
{
#if PLATFORM_ANDROID
	return Has(FilesFile("reflux_opengl"));
#else
	return false;
#endif
}
void DGChooseOpenGL(bool bOn)
{
#if PLATFORM_ANDROID
	const std::string F = FilesFile("reflux_opengl"); if (bOn) Touch(F); else if (!F.empty()) unlink(F.c_str());
	unlink(FilesFile("reflux_opengl_trying").c_str());
	unlink(FilesFile("reflux_opengl_failed").c_str()); unlink(FilesFile("reflux_vulkan_trying").c_str()); unlink(FilesFile("reflux_vulkan_trying2").c_str());
#endif
}
bool DGSwappyOff()
{
#if PLATFORM_ANDROID
	return Has(FilesFile("reflux_noswappy"));
#else
	return false;
#endif
}
void DGSetSwappyOff(bool bOff)
{
#if PLATFORM_ANDROID
	const std::string F = FilesFile("reflux_noswappy"); if (bOff) Touch(F); else if (!F.empty()) unlink(F.c_str());
#endif
}
static FString Memory()
{
	const FPlatformMemoryStats S = FPlatformMemory::GetStats(); const double M = 1. / (1 << 20);
	return FString::Printf(TEXT("%.0f MB used, %.0f MB at most, %.0f of %.0f MB free on the device; %s"), S.UsedPhysical * M, S.PeakUsedPhysical * M, S.AvailablePhysical * M, S.TotalPhysical * M, *FDGAssets::PicturesSay());
}
/** How far the start came, what draws the picture, and the memory every 10 s. */
static struct FDGCrumbs
{
	FDGCrumbs()
	{
#if !PLATFORM_ANDROID
		if (!FString(FCommandLine::IsInitialized() ? FCommandLine::Get() : TEXT("")).Contains(TEXT("DGNotes"))) { FCoreDelegates::GetOnPostEngineInit().AddLambda([] { if (FParse::Param(FCommandLine::Get(), TEXT("DGNotes"))) Watch(); }); return; }
#endif
		DGCrumb(TEXT("start: program loaded"));
		FCoreDelegates::TSConfigReadyForUse().AddLambda([]
		{
			DGCrumb(TEXT("start: settings read"));
#if PLATFORM_ANDROID
			// Before the graphics start: the experimental OpenGL choice. "trying" stays until the first second of pictures is drawn, so a start that fails with it goes back to Vulkan next time.
			const std::string Gl = FilesFile("reflux_opengl"), Trying = FilesFile("reflux_opengl_trying");
			// Vulkan that crashed twice in a row before its first second of pictures (some Mali drivers, while preparing the first shaders, before the test menu can be reached): OpenGL from now on.
			// Never again once OpenGL has failed too ("reflux_opengl_failed"), so a phone where both fail does not swap back and forth.
			const std::string VkTry = FilesFile("reflux_vulkan_trying"), VkTry2 = FilesFile("reflux_vulkan_trying2"), GlFailed = FilesFile("reflux_opengl_failed");
			if (!Has(Gl) && !Has(GlFailed))
			{
				if (Has(VkTry2)) { unlink(VkTry.c_str()); unlink(VkTry2.c_str()); Touch(Gl); DGCrumb(TEXT("start: Vulkan crashed twice before the first pictures: trying OpenGL")); }
				else if (Has(VkTry)) { unlink(VkTry.c_str()); Touch(VkTry2); } else Touch(VkTry);
			}
			if (Has(Gl))
			{
				if (Has(Trying)) { unlink(Gl.c_str()); unlink(Trying.c_str()); Touch(GlFailed); DGCrumb(TEXT("start: OpenGL did not get going last time: back to Vulkan")); }
				else if (IConsoleVariable* V = IConsoleManager::Get().FindConsoleVariable(TEXT("r.Android.DisableVulkanSupport"))) { Touch(Trying); V->Set(1, ECVF_SetByConsole); DGCrumb(TEXT("start: drawing with OpenGL")); }
			}
			if (Has(FilesFile("reflux_noswappy"))) if (IConsoleVariable* V = IConsoleManager::Get().FindConsoleVariable(TEXT("a.UseSwappyForFramePacing"))) { V->Set(0, ECVF_SetByConsole); DGCrumb(TEXT("start: frame pacing (Swappy) off, chosen in the test menu")); }
#endif
			// "PostSplashScreen" comes before the graphics driver is started, "PreEarlyLoadingScreen" after it
			IPluginManager::Get().OnLoadingPhaseComplete().AddLambda([](ELoadingPhase::Type P, bool) { DGCrumb(FString(TEXT("start: phase ")) + ELoadingPhase::ToString(P) + (GDynamicRHI ? FString(TEXT(", drawing with ")) + GDynamicRHI->GetName() : FString())); });
		});
		FCoreDelegates::GetOnPostEngineInit().AddLambda([] { DGCrumb(FString::Printf(TEXT("start: engine ready, %s, %s, driver %s"), GDynamicRHI ? GDynamicRHI->GetName() : TEXT("no graphics"), *GRHIAdapterName, *GRHIAdapterUserDriverVersion)); Watch(); });
		FCoreDelegates::OnFEngineLoopInitComplete.AddLambda([] { DGCrumb(TEXT("start: finished")); });
		FCoreDelegates::OnEndFrame.AddLambda([] { static int32 N = 0; if (++N == 1 || N == 60) DGCrumb(FString::Printf(TEXT("picture %d drawn"), N));
#if PLATFORM_ANDROID
			if (N == 60) { unlink(FilesFile("reflux_opengl_trying").c_str()); unlink(FilesFile("reflux_vulkan_trying").c_str()); unlink(FilesFile("reflux_vulkan_trying2").c_str()); }
#endif
		});
	}
	static void Watch()
	{
		DGCrumb(TEXT("memory: ") + Memory());
		FTSTicker::GetCoreTicker().AddTicker(FTickerDelegate::CreateLambda([](float)
		{
			DGCrumb(TEXT("memory: ") + Memory());
#if PLATFORM_ANDROID
			// Nearly full: let go of every picture nothing shows, at most once a minute. (Not from FCoreDelegates::GetMemoryTrimDelegate: that is also sent after every clean-up, so it would call itself.)
			static double Last = -60; const double Now = FPlatformTime::Seconds();
			if (Now - Last > 60 && FPlatformMemory::GetStats().AvailablePhysical < 300ull << 20) { Last = Now; DGCrumb(TEXT("memory is short: letting pictures go")); FDGAssets::Tidy(true); }
#endif
			return true;
		}), 10.f);
	}
} GDGCrumbs;
