# Build from the solution root with BuildKit. The default target is api.
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS sdk
WORKDIR /src

FROM sdk AS api-build
COPY StackMedicAI.Domain/StackMedicAI.Domain.csproj StackMedicAI.Domain/
COPY StackMedicAI.Application/StackMedicAI.Application.csproj StackMedicAI.Application/
COPY StackMedicAI.Infrastructure/StackMedicAI.Infrastructure.csproj StackMedicAI.Infrastructure/
COPY StackMedicAI.API/StackMedicAI.API.csproj StackMedicAI.API/
RUN dotnet restore StackMedicAI.API/StackMedicAI.API.csproj
COPY StackMedicAI.Domain/ StackMedicAI.Domain/
COPY StackMedicAI.Application/ StackMedicAI.Application/
COPY StackMedicAI.Infrastructure/ StackMedicAI.Infrastructure/
COPY StackMedicAI.API/ StackMedicAI.API/
RUN dotnet publish StackMedicAI.API/StackMedicAI.API.csproj -c Release --no-restore -p:UseAppHost=false -o /out

FROM sdk AS web-build
COPY StackMedicAI.Domain/StackMedicAI.Domain.csproj StackMedicAI.Domain/
COPY StackMedicAI.Application/StackMedicAI.Application.csproj StackMedicAI.Application/
COPY StackMedicAI/StackMedicAI.Shared/StackMedicAI.Shared.csproj StackMedicAI/StackMedicAI.Shared/
COPY StackMedicAI/StackMedicAI.Web/StackMedicAI.Web.csproj StackMedicAI/StackMedicAI.Web/
RUN dotnet restore StackMedicAI/StackMedicAI.Web/StackMedicAI.Web.csproj
COPY StackMedicAI.Domain/ StackMedicAI.Domain/
COPY StackMedicAI.Application/ StackMedicAI.Application/
COPY StackMedicAI/StackMedicAI.Shared/ StackMedicAI/StackMedicAI.Shared/
COPY StackMedicAI/StackMedicAI.Web/ StackMedicAI/StackMedicAI.Web/
RUN dotnet publish StackMedicAI/StackMedicAI.Web/StackMedicAI.Web.csproj -c Release --no-restore -p:UseAppHost=false -o /out

FROM sdk AS demo-build
COPY StackMedicAI.DemoAPI/StackMedicAI.DemoAPI.csproj StackMedicAI.DemoAPI/
RUN dotnet restore StackMedicAI.DemoAPI/StackMedicAI.DemoAPI.csproj
COPY StackMedicAI.DemoAPI/ StackMedicAI.DemoAPI/
RUN dotnet publish StackMedicAI.DemoAPI/StackMedicAI.DemoAPI.csproj -c Release --no-restore -p:UseAppHost=false -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 ASPNETCORE_ENVIRONMENT=Production \
    Logging__LogLevel__Default=Warning PROBE_PATH=/health
EXPOSE 8080
USER $APP_UID
# Noble includes Bash. Check the HTTP status without installing a client.
HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD ["bash", "-ec", "exec 3<>/dev/tcp/127.0.0.1/8080; printf 'GET %s HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' \"$PROBE_PATH\" >&3; read -r proto status rest <&3; test \"$status\" = 200"]

FROM runtime AS demo
ENV PROBE_PATH=/api/demo/success
COPY --from=demo-build /out/ ./
ENTRYPOINT ["dotnet", "StackMedicAI.DemoAPI.dll"]

FROM runtime AS web
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys
COPY --from=web-build /out/ ./
ENTRYPOINT ["dotnet", "StackMedicAI.Web.dll"]

FROM runtime AS api
COPY --from=api-build /out/ ./
COPY KnowledgeBase/ /app/KnowledgeBase/
ENV KnowledgeFile=/app/KnowledgeBase/Datasets/api_error_knowledge.json
ENTRYPOINT ["dotnet", "StackMedicAI.API.dll"]
