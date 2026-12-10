#!/usr/bin/env bash
set -euo pipefail
dotnet build CurrencyConverter.sln --configuration Release -p:EnableWindowsTargeting=true
