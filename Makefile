.PHONY: build run publish clean

DESKTOP_PROJECT := desktop/AcademicManager.Desktop.csproj
CONFIGURATION ?= Release
PUBLISH_ARGS ?=

build:
	dotnet build $(DESKTOP_PROJECT)

run:
	dotnet run --project $(DESKTOP_PROJECT)

publish:
	dotnet publish $(DESKTOP_PROJECT) -c $(CONFIGURATION) $(PUBLISH_ARGS)

clean:
	dotnet clean $(DESKTOP_PROJECT)
	rm -rf desktop/bin desktop/obj
	@echo "UI clean complete."
