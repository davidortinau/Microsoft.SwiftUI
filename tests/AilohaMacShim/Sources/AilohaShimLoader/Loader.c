#include <stdio.h>
#include "AilohaShimLoader.h"

extern void ailoha_shim_start(void);

void ailoha_shim_loader_marker(void) {}

__attribute__((constructor)) static void ailoha_shim_init(void) {
    fprintf(stderr, "AILOHA_SHIM loaded\n");
    ailoha_shim_start();
}
