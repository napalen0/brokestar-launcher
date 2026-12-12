# Compatibility for existing build jobs: package VODKA, never the older engine.
& (Join-Path $PSScriptRoot 'release-vodka.ps1') @args
