<template>
  <!-- Deferred, as on first load the page renders before the layout around it is in the document. -->
  <Teleport defer to="#page-actions"><slot /></Teleport>
</template>
