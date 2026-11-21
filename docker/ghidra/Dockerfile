# Headless Ghidra for exporting analysis of the Ultima I executables.
# Java lives only inside this image; nothing is installed on the host.
FROM eclipse-temurin:21-jdk-noble

ARG GHIDRA_VERSION=12.1.4
ARG GHIDRA_DATE=20260921
ARG GHIDRA_SHA256=ddac49f903da9d5bac833e5cc79395098b9c33cfd3279be5f31bd00387d2d4db

RUN apt-get update \
 && apt-get install -y --no-install-recommends unzip curl ca-certificates \
 && rm -rf /var/lib/apt/lists/* \
 && curl -fsSL -o /tmp/ghidra.zip \
      "https://github.com/NationalSecurityAgency/ghidra/releases/download/Ghidra_${GHIDRA_VERSION}_build/ghidra_${GHIDRA_VERSION}_PUBLIC_${GHIDRA_DATE}.zip" \
 && echo "${GHIDRA_SHA256}  /tmp/ghidra.zip" | sha256sum -c - \
 && unzip -q /tmp/ghidra.zip -d /opt \
 && mv "/opt/ghidra_${GHIDRA_VERSION}_PUBLIC" /opt/ghidra \
 && rm /tmp/ghidra.zip

ENV GHIDRA_HOME=/opt/ghidra
COPY scripts/ /scripts/
COPY run.sh /run.sh
RUN sed -i 's/\r$//' /run.sh && chmod +x /run.sh

# /game    : game folder, mounted read-only
# /out     : export output
# /symbols : optional <EXE>.csv rename files, mounted read-only
ENTRYPOINT ["/run.sh"]
CMD ["ULTIMA.EXE", "GEN.EXE", "OUT.EXE", "SPACE.EXE", "MONDAIN.EXE"]
