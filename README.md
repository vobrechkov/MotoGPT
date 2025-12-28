# MotoGPT Sample Car Search / OpenAI Apps SDK App

MotoGPT is a sample application demonstrating how to create a ChatGPT app UI and connect it with an existing application.

# Technology Stack

.NET Aspire 13 for project orchestration 
.NET 10 APIs following DDD using micro-services architecture 
.Node for OpenAI Apps SDK App UI
PostgreSQL for relational database store
Entity Framework Core 

# Architecture

## Services (APIs)

- OpenAPI: The API should be well documented as it will be exposed via MCP and consumed by OpenAI Apps SDK
  * What's New: https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-10.0?view=aspnetcore-10.0
- Minimal APIs: Follows latest patterns for minimal APIs
  * Official Docs: https://learn.microsoft.com/en-us/aspnet/core/tutorials/min-web-api?view=aspnetcore-10.0&tabs=visual-studio
- FluentValidation: Uses FluentValidation to validate endpoints
  * GitHub: https://github.com/FluentValidation/FluentValidation
  * Official Site: https://docs.fluentvalidation.net/en/latest/
- Adopt modern pattern that with clean separation of individual API endpoints; Do not declare in-line in `Program.cs` 
  * API Design Patterns: https://medium.com/@arundeshan/building-a-custom-response-handler-for-net-minimal-apis-cef2a7b09413

### Vehicle Search API

An API that exposes standard endpoints for searching vehicles. 

### Vehicle Reservation API

An API that allows customers to reserve a test drive for a chosen vehicle. 

### Examples Vehicle APIs:

- https://docs.carapis.com/parsers/cargurus.com/api-reference
- https://carapi.app/docs

## OpenAI App UI

The ChatGPT front-end for interacting with the Vehicle Search and Vehicle Purchase API. The goal is to showcase an example ChatGPT app that allows users to find vehicles and, optionally, schedule a test drive. 

### OpenAI Apps SDK Examples:
- https://github.com/openai/openai-apps-sdk-examples/tree/main/kitchen_sink_server_node
- https://github.com/openai/openai-apps-sdk-examples/blob/main/pizzaz_server_node

### OpenAI Apps SDK Documentation:
- https://developers.openai.com/apps-sdk

# Goal

Create a fully functioning example solution (MVP) that satisfied the above requirements. 