// Configuración para `npm run studio` / CLI. El backend renderiza con scripts/render.mjs, que fija lo mismo por código.
import { Config } from '@remotion/cli/config';

Config.setVideoImageFormat('jpeg');
Config.setCodec('h264');
Config.setPixelFormat('yuv420p');
Config.setOverwriteOutput(true);
