---
layout: home
title: Terp
titleTemplate: Small foundation libraries for .NET
description: Small foundation libraries for .NET apps. Host setup, startup gates, metrics helpers, backoff and Akka.NET helpers.
hero:
  name: Terp
  text: Small foundation libraries for .NET
  tagline: Host setups, startup gates, metrics helpers, backoff and Akka.NET helpers. Native AOT and trimming safe.
  image:
    src: /logo.svg
    alt: Terp
  actions:
    - theme: brand
      text: Getting started
      link: /getting-started
    - theme: alt
      text: Terp
      link: /terp/
---

## Packages

| Package | What it holds | Version | Install |
| --- | --- | --- | --- |
| `Terp` | Host setups and startup gates, diagnostics and metrics helpers, resilience, network and date helpers. Depends on the Microsoft.Extensions abstractions only. | [![NuGet](https://img.shields.io/nuget/v/Terp?style=flat-square)](https://www.nuget.org/packages/Terp) | <InstallCommand cmd="dotnet add package Terp" /> |
| `Terp.Akka` | Akka.NET helpers on Akka.Hosting: actor system setup, resolving actors, a registry and backoff supervision. Builds on `Terp`. | [![NuGet](https://img.shields.io/nuget/v/Terp.Akka?style=flat-square)](https://www.nuget.org/packages/Terp.Akka) | <InstallCommand cmd="dotnet add package Terp.Akka" /> |

Both packages share one version and are always released together. `Terp` is [Native AOT and trimming safe](/terp/#trimming-and-native-aot) — no reflection, no assembly scanning.

## Where to start

- [Getting started](/getting-started) shows a host with one setup and one startup gate.
- [Terp](/terp/) explains setups, their order and gates.
- [Terp.Akka](/akka/) covers the actor system setup and its helpers.
