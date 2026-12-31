import { useCallback, useEffect, useMemo, useState } from "react";
import {
  ArrowLeft, Blocks, Box, ChevronDown, Code2, Component, Factory, FileText, Grid2X2,
  Layers3, List, Maximize2, Minimize2, Minus, Monitor, Plus, Search, ShieldCheck, Smartphone, Tablet
} from "lucide-react";
import { Button, Typography, UIRenderer } from "@eaos/ui";
import {
  createPlatformCatalogueClient,
  type AdminAssetSummary,
  type AdminVersionDto,
  type PlatformCatalogueClient
} from "@eaos/ui/admin-experience";
import { smpAccessToken } from "../auth/SmpSignIn";
import "./druchi-blocks-library.css";