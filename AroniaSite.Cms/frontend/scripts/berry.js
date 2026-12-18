/*
 * The Aronia berry as a live WebGL element. Shaders, mesh and lighting are taken verbatim from the logo studio
 * (assets/brand/aronia-logo-studio.html, preset "midnight"); only the UI binding is new.
 *
 *   const berry = AroniaBerry.mount(canvas, { motion: 'float' | 'orbit' | 'cursor' | 'spin' | 'still', drag: true });
 *   berry.setPose(yaw, pitch)      // eased
 *   berry.nudge(dYaw, dPitch)      // adds spin velocity
 *   berry.set({ ...state })        // any preset field (colours, lighting, calyx)
 */
(function () {
  'use strict';
  const DEFAULT_PRESET = {
    shaderMode: 0,
    lightAz: 34, lightEl: 29,
    keyIntensity: 0.70, lightWrap: 0.34, ambient: 0.07,
    rimIntensity: 0.85, rimAngle: -114, studioArcs: 0.90, shadowOpacity: 0.36,
    roughness: 0.15, specIntensity: 1.30, fresnelBloom: 0.35, sss: 0.70,
    bandSteps: 0, bandSoftness: 0.10, microTex: 0.02,
    colorShadow: '#030209', colorMid: '#0e0b24', colorLit: '#221d48',
    colorHi: '#c3c9f2', colorRim: '#4c5fc4',
    colorSheen: '#f3f3ff', colorJuice: '#8a1a4e', colorCalyx: '#2b1f17', calyxTint: 0.6,
    calyxSize: 0.35, calyxDepth: 0.13, calyxBevel: 0.049, calyxInner: 0.52, calyxLip: 0.022,
    calyxTwist: 5, calyxDark: 0.80, organic: 0.64, fov: 26
  };
  const DEFAULT_POSE = { yaw: 0.50, pitch: -0.36 };
  // On a dark ground the near-black berry needs more rim light to keep its outline: mount(canvas, { ground: 'dark' }).
  const DARK_GROUND = { rimIntensity: 2.3, colorRim: '#7d92f4', fresnelBloom: 0.70, keyIntensity: 0.90, ambient: 0.11, colorHi: '#d4d9fb' };

    function buildStarConformingSphere(nRings, nTheta) {
      const params = [];
      for (let j = 0; j <= nRings; j++) {
        const u = j / nRings;
        for (let i = 0; i <= nTheta; i++) {
          const theta = (i / nTheta) * Math.PI * 2.0;
          params.push(u, theta);
        }
      }

      const stride = nTheta + 1;
      const triIndices = [];
      const wireIndices = [];

      for (let j = 0; j < nRings; j++) {
        for (let i = 0; i < nTheta; i++) {
          const a = j * stride + i;
          const b = (j + 1) * stride + i;
          const c = (j + 1) * stride + (i + 1);
          const d = j * stride + (i + 1);

          // Outward CCW winding: (+drho) x (+dtheta) = +p
          triIndices.push(a, b, c, a, c, d);

          // Clean quad-topology wireframe (ring loops + meridians)
          wireIndices.push(a, b, a, d);
        }
      }

      return {
        params: new Float32Array(params),
        indices: new Uint16Array(triIndices),
        wireIndices: new Uint16Array(wireIndices),
        triCount: triIndices.length / 3
      };
    }

    // =========================================================================
    // 3. GLSL Shaders (Shared C-infinity smooth 5-point star + 3D berry math)
    // =========================================================================
    const SHARED_BERRY_GLSL = `
      uniform float uCalyxSize;
      uniform float uCalyxDepth;
      uniform float uCalyxBevel;
      uniform float uCalyxInner;
      uniform float uCalyxLip;
      uniform float uCalyxTwist;
      uniform float uOrganic;
      uniform float uMicroTex;

      // Smooth 3D value noise for botanical skin micro-dimples & waxy bloom
      float hash31(vec3 p) {
        p = fract(p * 0.1031);
        p += dot(p, p.yzx + 33.33);
        return fract((p.x + p.y) * p.z);
      }

      float noise3D(vec3 p) {
        vec3 i = floor(p);
        vec3 f = fract(p);
        f = f * f * (3.0 - 2.0 * f);
        float n000 = hash31(i + vec3(0.0, 0.0, 0.0));
        float n100 = hash31(i + vec3(1.0, 0.0, 0.0));
        float n010 = hash31(i + vec3(0.0, 1.0, 0.0));
        float n110 = hash31(i + vec3(1.0, 1.0, 0.0));
        float n001 = hash31(i + vec3(0.0, 0.0, 1.0));
        float n101 = hash31(i + vec3(1.0, 0.0, 1.0));
        float n011 = hash31(i + vec3(0.0, 1.0, 1.0));
        float n111 = hash31(i + vec3(1.0, 1.0, 1.0));
        float nx00 = mix(n000, n100, f.x);
        float nx10 = mix(n010, n110, f.x);
        float nx01 = mix(n001, n101, f.x);
        float nx11 = mix(n011, n111, f.x);
        float nxy0 = mix(nx00, nx10, f.y);
        float nxy1 = mix(nx01, nx11, f.y);
        return mix(nxy0, nxy1, f.z);
      }

      // C-infinity smooth 5-pointed star angular radius R(theta) in radians
      // Tip at cos(5*theta)=+1 (rOut), valley at cos(5*theta)=-1 (rOut * uCalyxInner)
      float starRadius(float theta) {
        float rOut = uCalyxSize;
        float rIn = uCalyxSize * uCalyxInner;
        float c5 = clamp(cos(5.0 * theta) * 0.970, -1.0, 1.0);
        float phi = acos(c5) * 0.2;
        const float s36 = 0.587785252292; // sin(pi/5)
        const float pi5 = 0.628318530718; // pi/5
        return (rOut * rIn * s36) / (rOut * sin(phi) + rIn * sin(pi5 - phi));
      }

      // Returns vec3(displacedRadius, calyxMask, calyxRim)
      vec3 evalBerryMetrics(vec3 p, bool includeMicro) {
        float rho = acos(clamp(p.z, -1.0, 1.0));
        float frontGate = smoothstep(0.05, 0.45, p.z);

        float xyLen = length(p.xy);
        float theta = (xyLen > 0.0001) ? (atan(p.y, p.x) - uCalyxTwist) : 0.0;

        // Exact perpendicular arc-length signed distance to the smooth 5-point star
        float R = uCalyxSize * uCalyxInner;
        float sd = -R;
        if (xyLen > 0.0001) {
          R = starRadius(theta);
          float R2 = starRadius(theta + 0.002);
          float dRdTh = (R2 - R) / 0.002;
          float slopeScale = sqrt(1.0 + (dRdTh * dRdTh) / max(R * R, 0.01));
          sd = (rho - R) / slopeScale;
        }

        // Smooth C2 bevel into star cavity (strictly ascending smoothstep for GLSL ES 1.00)
        float bevel = max(0.014, uCalyxBevel);
        float cavity = (1.0 - smoothstep(-bevel * 0.85, bevel * 0.85, sd)) * frontGate;
        float cavitySmooth = cavity * cavity * (3.0 - 2.0 * cavity);

        // Subtle inner basin dome (sculpted botanical calyx floor)
        float distFrac = clamp(rho / max(0.05, R), 0.0, 1.0);
        float innerShape = 0.78 + 0.22 * smoothstep(0.0, 0.90, distFrac);

        // Raised fleshy crown rim just outside star boundary
        float rimWidth = max(0.052, bevel * 1.45);
        float rimDist = (sd - bevel * 0.95) / rimWidth;
        float rim = exp(-rimDist * rimDist) * frontGate;

        // Subtle botanical shape: slightly oblate along calyx axis + faint 5-fold berry lobes
        float equator = 1.0 - p.z * p.z;
        float lobes = cos(5.0 * theta) * equator * 0.018 * uOrganic;
        float oblate = -0.042 * p.z * p.z * uOrganic;
        float asym = (noise3D(p * 2.4 + 1.7) - 0.5) * 0.028 * uOrganic;

        float micro = 0.0;
        if (includeMicro && uMicroTex > 0.001) {
          float n1 = noise3D(p * 18.0) * 0.65 + noise3D(p * 38.0) * 0.35;
          micro = (n1 - 0.5) * 0.0085 * uMicroTex * (1.0 - 0.5 * cavitySmooth);
        }

        float radius = 1.0 + oblate + lobes + asym - uCalyxDepth * cavitySmooth * innerShape + uCalyxLip * rim + micro;
        return vec3(radius, cavitySmooth, rim);
      }

      vec3 berryPos(vec3 p, bool includeMicro) {
        vec3 m = evalBerryMetrics(p, includeMicro);
        return p * m.x;
      }
    `;

    const VERT_SRC = `
      precision highp float;
      attribute vec2 aParam; // x = ring u in [0,1], y = thetaBase in [0, 2*pi]

      uniform mat4 uModel;
      uniform mat4 uViewProj;
      uniform float uWirePush;

      ${SHARED_BERRY_GLSL}

      varying vec3 vSpherePos;
      varying vec3 vWorldPos;

      void main() {
        float u = aParam.x;
        float thetaBase = aParam.y;

        // Place concentric mesh edge loops directly along the star's constant-distance bevel contours
        float R = starRadius(thetaBase);
        float R2 = starRadius(thetaBase + 0.002);
        float dRdTh = (R2 - R) / 0.002;
        float slopeScale = sqrt(1.0 + (dRdTh * dRdTh) / max(R * R, 0.01));

        float bevel = max(0.014, uCalyxBevel);
        float bIn = min(bevel * 1.15 * slopeScale, R * 0.55);
        float bOut = min(bevel * 1.85 * slopeScale, 0.45);

        float rho;
        if (u <= 0.22) {
          float t = u / 0.22;
          rho = t * (R - bIn);
        } else if (u <= 0.52) {
          float t = (u - 0.22) / 0.30;
          rho = (R - bIn) + t * (bIn + bOut);
        } else {
          float t = (u - 0.52) / 0.48;
          float tEase = 0.55 * t + 0.45 * t * t;
          rho = (R + bOut) + (3.14159265 - (R + bOut)) * tEase;
        }

        float thetaWorld = thetaBase + uCalyxTwist;
        float sinR = sin(rho);
        vec3 unitP = vec3(sinR * cos(thetaWorld), sinR * sin(thetaWorld), cos(rho));

        vec3 localPos = berryPos(unitP, false);
        localPos += unitP * uWirePush;
        vec4 worldPos = uModel * vec4(localPos, 1.0);
        vSpherePos = unitP;
        vWorldPos = worldPos.xyz;
        gl_Position = uViewProj * worldPos;
      }
    `;

    const FRAG_SRC = `
      precision highp float;

      uniform mat4 uModel;
      uniform vec3 uCamPos;
      uniform vec3 uLightDir;
      uniform vec3 uRimDir;

      uniform int uShaderMode;
      uniform float uKeyIntensity;
      uniform float uLightWrap;
      uniform float uAmbient;
      uniform float uRimIntensity;
      uniform float uStudioArcs;
      uniform float uRoughness;
      uniform float uSpecIntensity;
      uniform float uFresnelBloom;
      uniform float uSSS;
      uniform float uBandSteps;
      uniform float uBandSoftness;
      uniform float uCalyxDark;

      uniform vec3 uColorShadow;
      uniform vec3 uColorMid;
      uniform vec3 uColorLit;
      uniform vec3 uColorHi;
      uniform vec3 uColorRim;
      uniform vec3 uColorSheen;
      uniform vec3 uColorJuice;
      uniform vec3 uColorCalyx;
      uniform float uCalyxTint;

      ${SHARED_BERRY_GLSL}

      varying vec3 vSpherePos;
      varying vec3 vWorldPos;

      // Smooth stepped banding helper for Concept 2 cel look
      float bandQuantize(float x, float steps, float softness) {
        if (steps < 1.5) return x;
        float scaled = clamp(x, 0.0, 0.9999) * steps;
        float idx = floor(scaled);
        float frac = fract(scaled);
        float s = clamp(softness * steps, 0.02, 0.49);
        float edge = smoothstep(0.5 - s, 0.5 + s, frac);
        return (idx + edge) / steps;
      }

      // 4-stop berry color gradient
      vec3 berryRamp(float t) {
        t = clamp(t, 0.0, 1.0);
        vec3 c1 = mix(uColorShadow, uColorMid, smoothstep(0.0, 0.40, t));
        vec3 c2 = mix(c1, uColorLit, smoothstep(0.32, 0.74, t));
        vec3 c3 = mix(c2, uColorHi, smoothstep(0.68, 1.0, t));
        return c3;
      }

      // GGX Microfacet specular distribution
      float ggxSpec(vec3 N, vec3 V, vec3 L, float rough) {
        vec3 H = normalize(V + L);
        float NdotH = max(dot(N, H), 0.0);
        float NdotL = max(dot(N, L), 0.0);
        float NdotV = max(dot(N, V), 0.001);
        float a = rough * rough;
        float a2 = a * a;
        float denom = (NdotH * NdotH) * (a2 - 1.0) + 1.0;
        float D = a2 / (3.14159265 * denom * denom + 0.00001);
        float F = 0.04 + 0.96 * pow(max(1.0 - max(dot(H, V), 0.0), 0.0001), 5.0);
        float k = (rough + 1.0) * (rough + 1.0) * 0.125;
        float Gv = NdotV / (NdotV * (1.0 - k) + k);
        float Gl = NdotL / (NdotL * (1.0 - k) + k);
        return (D * F * Gv * Gl) / (4.0 * NdotV * NdotL + 0.001) * NdotL;
      }

      void main() {
        vec3 p = normalize(vSpherePos);

        // Build orthonormal tangent frame on the unit sphere
        vec3 refUp = abs(p.y) < 0.98 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0);
        vec3 T = normalize(cross(refUp, p));
        vec3 B = cross(p, T);

        // Compute exact pixel-accurate 3D normal from displaced surface
        float eps = 0.0028;
        vec3 P0 = berryPos(p, true);
        vec3 Pt = berryPos(normalize(p + T * eps), true);
        vec3 Pb = berryPos(normalize(p + B * eps), true);
        vec3 N_local = normalize(cross(Pt - P0, Pb - P0));

        // Base smooth sphere normal (GLSL ES 1.00 safe transform)
        vec3 N_smooth = normalize((uModel * vec4(p, 0.0)).xyz);
        vec3 N = normalize((uModel * vec4(N_local, 0.0)).xyz);

        vec3 metrics = evalBerryMetrics(p, false);
        float calyxMask = metrics.y;
        float calyxRim = metrics.z;

        vec3 V = normalize(uCamPos - vWorldPos);
        vec3 L = normalize(uLightDir);
        vec3 Lrim = normalize(uRimDir);
        vec3 H = normalize(V + L);

        float NdotL = dot(N, L);
        float NdotV = max(dot(N, V), 0.0);
        float NdotH = max(dot(N, H), 0.0);
        float oneMinusV = max(1.0 - NdotV, 0.0001);
        float fresnel = pow(oneMinusV, 3.0);
        float fresnelSoft = pow(oneMinusV, 1.85);

        // Wrap diffuse response
        float wrapDiff = clamp((NdotL + uLightWrap) / (1.0 + uLightWrap), 0.0, 1.0);
        float litVal = clamp(wrapDiff * uKeyIntensity, 0.0, 1.0);

        // Optional cel banding (works in any mode if bandSteps > 0, or automatically strong in mode 1)
        float effectiveBands = uBandSteps;
        float bandedLit = (effectiveBands > 0.5)
          ? bandQuantize(litVal, effectiveBands, uBandSoftness)
          : litVal;

        vec3 col = vec3(0.0);

        // -------------------------------------------------------------------
        // MODE 0: Glossy Studio (Concept 1)
        // -------------------------------------------------------------------
        if (uShaderMode == 0) {
          float baseT = clamp(uAmbient * 0.45 + bandedLit * 0.92, 0.0, 1.0);
          col = berryRamp(baseT);

          // Soft radiant key bloom
          float broadSpec = pow(max(NdotH, 0.0001), mix(24.0, 5.0, uRoughness)) * (0.42 * uSpecIntensity);
          float tightSpec = ggxSpec(N, V, L, max(0.08, uRoughness)) * (0.45 * uSpecIntensity);
          vec3 specColor = mix(uColorHi, uColorSheen, 0.55);
          col += specColor * (broadSpec + tightSpec) * (1.0 - 0.72 * calyxMask);

          // Subsurface berry magenta glow near shadow terminator
          float termArg = (NdotL - 0.08) / 0.42;
          float terminator = exp(-termArg * termArg);
          col += uColorJuice * terminator * uSSS * 0.35 * (1.0 - 0.6 * calyxMask);

          // Rim & bottom-left bounce light
          float rimDot = max(dot(N, Lrim), 0.0);
          float rimBand = pow(oneMinusV, 2.2) * (0.35 + 0.65 * rimDot);
          col += uColorRim * rimBand * uRimIntensity * 0.85;

          // Subtle powdery Fresnel edge
          col = mix(col, mix(uColorRim, uColorHi, 0.35), fresnel * uFresnelBloom * 0.45);
        }

        // -------------------------------------------------------------------
        // MODE 1: Layered Banded Cel (Concept 2)
        // -------------------------------------------------------------------
        else if (uShaderMode == 1) {
          float steps = max(effectiveBands, 3.0);
          float soft = uBandSoftness;

          // Primary directional bands
          float b1 = bandQuantize(clamp(wrapDiff * uKeyIntensity, 0.0, 1.0), steps, soft);

          // Secondary offset overlapping crescent arc (gives Concept 2's layered sweeping arcs!)
          vec3 L_arc = normalize(vec3(L.x - 0.62, L.y + 0.38, L.z + 0.25));
          float d2 = clamp((dot(N_smooth, L_arc) + 0.32) / 1.32, 0.0, 1.0);
          float arc2 = smoothstep(0.56 - soft, 0.56 + soft, d2);

          // Lower-left sweeping crescent shadow/rim overlap
          vec3 L_arc3 = normalize(vec3(-L.x * 0.7 - 0.35, -L.y * 0.6 - 0.2, 0.45));
          float d3 = clamp((dot(N_smooth, L_arc3) + 0.25) / 1.25, 0.0, 1.0);
          float arc3 = smoothstep(0.62 - soft, 0.62 + soft, d3);

          // Combine overlapping tonal layers
          float layered = clamp(uAmbient * 0.45 + b1 * 0.72 + arc2 * 0.22 - arc3 * 0.14, 0.0, 1.0);
          col = berryRamp(layered);

          // Crisp overlapping translucent highlight veil from secondary arc
          float outerRim = smoothstep(0.55 - soft, 0.55 + soft, 1.0 - NdotV);
          col = mix(col, mix(uColorShadow, uColorRim, 0.42), outerRim * 0.28 * (0.4 + 0.6 * uRimIntensity));

          // Soft graphic specular disc
          float celSpec = smoothstep(0.88 - uRoughness * 0.2, 0.92 - uRoughness * 0.15, NdotH);
          col += uColorHi * celSpec * uSpecIntensity * 0.28 * (1.0 - 0.8 * calyxMask);
        }

        // -------------------------------------------------------------------
        // MODE 2: Botanical PBR (Waxy Chokeberry with Epicuticular Bloom)
        // -------------------------------------------------------------------
        else if (uShaderMode == 2) {
          float diff = clamp(max(NdotL, 0.0) * uKeyIntensity, 0.0, 1.0);
          float baseT = clamp(uAmbient * 0.35 + bandedLit * 0.88, 0.0, 1.0);
          vec3 albedo = berryRamp(baseT);

          // Organic skin patchiness
          float skinPatch = noise3D(p * 6.5) * 0.6 + noise3D(p * 15.0) * 0.4;
          float roughLocal = clamp(uRoughness + (skinPatch - 0.5) * 0.14 * uMicroTex, 0.08, 0.92);

          // Physically inspired GGX highlight
          float spec = ggxSpec(N, V, L, roughLocal) * uSpecIntensity * 0.95;
          vec3 specCol = mix(uColorSheen, uColorHi, 0.25);

          // Characteristic powdery bluish-lavender waxy "bloom" on real aronia berries
          float bloomNoise = 0.72 + 0.28 * noise3D(p * 8.5 + vec3(2.1, 0.7, 4.3));
          float bloom = fresnelSoft * uFresnelBloom * bloomNoise * (1.0 - 0.55 * calyxMask);
          vec3 bloomTint = mix(uColorRim, uColorSheen, 0.45);

          // Warm ruby subsurface scatter
          float backArg = clamp(dot(-V, L) * 0.5 + 0.5, 0.0001, 1.0);
          float sssBell = (NdotL - 0.05) / 0.35;
          float sssTerm = (backArg * backArg) * fresnelSoft + exp(-sssBell * sssBell) * 0.5;
          vec3 sssCol = uColorJuice * sssTerm * uSSS * 0.65;

          float rimDot = max(dot(N, Lrim), 0.0);
          vec3 rimCol = uColorRim * pow(oneMinusV, 2.5) * (0.25 + 0.75 * rimDot) * uRimIntensity * 0.75;

          col = albedo * (0.28 + 0.72 * diff + uAmbient * 0.5) + sssCol + rimCol + specCol * spec * (1.0 - 0.7 * calyxMask);
          col = mix(col, bloomTint, clamp(bloom * 0.58, 0.0, 0.68));
        }

        // -------------------------------------------------------------------
        // MODE 3: Berry Glass / Translucent Gem
        // -------------------------------------------------------------------
        else if (uShaderMode == 3) {
          // Beer-Lambert depth absorption: darker near edges, luminous berry core
          float thickness = pow(max(NdotV, 0.0001), 0.75);
          vec3 absorption = mix(uColorShadow, uColorMid, thickness);

          // Internal backlit caustic glow opposite the key light
          float backGlow = pow(clamp(-NdotL * 0.65 + 0.45, 0.0001, 1.0), 1.8) * (0.35 + 0.65 * thickness);
          vec3 internal = mix(uColorLit, uColorHi, backGlow) * (backGlow * uSSS * 1.15 + bandedLit * 0.55);

          // Sharp dual Fresnel & glass specular
          float spec1 = ggxSpec(N, V, L, max(0.04, uRoughness)) * uSpecIntensity * 1.35;
          vec3 H2 = normalize(V + Lrim);
          float spec2 = pow(max(dot(N, H2), 0.0001), 42.0) * uRimIntensity * 0.65;

          float rimGlass = pow(oneMinusV, 2.6);
          col = absorption * (0.4 + uAmbient * 0.7) + internal * 0.92;
          col += mix(uColorHi, vec3(1.0), 0.75) * spec1 * (1.0 - 0.65 * calyxMask);
          col += mix(uColorRim, uColorHi, 0.5) * (rimGlass * (0.55 + uFresnelBloom * 0.85) + spec2);
        }

        // -------------------------------------------------------------------
        // MODE 4: Velvet Matte
        // -------------------------------------------------------------------
        else {
          float baseT = clamp(uAmbient * 0.52 + bandedLit * 0.85, 0.0, 1.0);
          col = berryRamp(baseT);

          // Soft Charlie/velvet sheen along grazing angles
          float velvetSheen = pow(oneMinusV, 2.1) * (0.45 + 0.55 * clamp(NdotL * 0.5 + 0.5, 0.0, 1.0));
          col += mix(uColorRim, uColorHi, 0.48) * velvetSheen * (0.45 + uFresnelBloom * 0.65);

          // Very soft broad diffuse lift
          float softSpec = pow(max(NdotH, 0.0001), 6.0) * uSpecIntensity * 0.22;
          col += uColorHi * softSpec * (1.0 - 0.7 * calyxMask);

          float rimDot = max(dot(N, Lrim), 0.0);
          col += uColorRim * pow(oneMinusV, 2.4) * rimDot * uRimIntensity * 0.5;
        }

        // -------------------------------------------------------------------
        // Curved Studio Softbox Reflection Arcs (Signature Concept 1 Look!)
        // -------------------------------------------------------------------
        if (uStudioArcs > 0.005) {
          vec3 R = reflect(-V, mix(N, N_smooth, 0.45));
          // Build light-oriented reflection basis (pole-safe)
          vec3 lUp = abs(L.y) < 0.96 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0);
          vec3 lRight = normalize(cross(lUp, L));
          vec3 lOrthoUp = cross(L, lRight);

          // Arc 1: Upper-left sweeping glossy highlight strip (Concept 1 top-left curve)
          vec3 arc1Dir = normalize(-lRight * 0.52 + lOrthoUp * 0.62 + vec3(0.0, 0.0, 0.58));
          float ring1 = abs(dot(N_smooth, V) - 0.52);
          float along1 = dot(N_smooth, arc1Dir);
          float arc1 = (1.0 - smoothstep(0.025, 0.11, ring1)) * smoothstep(0.50, 0.74, along1);
          float rGlide1 = smoothstep(0.55, 0.85, dot(R, normalize(vec3(-0.55, 0.68, 0.48))));
          float glossArc1 = clamp(arc1 * 0.75 + rGlide1 * arc1 * 0.45, 0.0, 1.0);

          // Arc 2: Lower-right curved accent highlight strip (Concept 1 bottom-right curve)
          vec3 arc2Dir = normalize(lRight * 0.58 - lOrthoUp * 0.54 + vec3(0.0, 0.0, 0.60));
          float ring2 = abs(dot(N_smooth, V) - 0.44);
          float along2 = dot(N_smooth, arc2Dir);
          float arc2 = (1.0 - smoothstep(0.018, 0.075, ring2)) * smoothstep(0.56, 0.80, along2);

          vec3 arcCol1 = mix(uColorHi, uColorSheen, 0.38);
          vec3 arcCol2 = mix(uColorRim, uColorSheen, 0.55);

          float maskOutCalyx = 1.0 - 0.92 * calyxMask;
          col += arcCol1 * glossArc1 * 0.48 * uStudioArcs * maskOutCalyx;
          col += arcCol2 * arc2 * 0.42 * uStudioArcs * maskOutCalyx;
        }

        // -------------------------------------------------------------------
        // Sculpted 5-Pointed Star Calyx Shading & Cavity AO
        // -------------------------------------------------------------------
        // Catchlight along the raised calyx crown rim
        float rimCatch = calyxRim * max(NdotL, 0.0) * 0.22 * uKeyIntensity;
        col += uColorHi * rimCatch * (1.0 - calyxMask);

        // Deep plum recessed star cavity with real 3D wall directional lighting
        float wallLit = clamp(dot(N, L) * 0.5 + 0.5, 0.0, 1.0);
        vec3 calyxBase = mix(uColorShadow * 0.78, uColorMid * 0.82, wallLit * 0.72 + 0.12);
        calyxBase = mix(calyxBase, uColorCalyx * (0.35 + 0.75 * wallLit), uCalyxTint);
        // Subtle inner highlight on the star floor (like Concept 1's delicate inner star sheen)
        float innerSheen = pow(max(dot(N, H), 0.0001), 10.0) * 0.16 * uSpecIntensity;
        calyxBase += mix(uColorMid, uColorHi, 0.45) * innerSheen;

        float cavityDarken = mix(1.0, 0.36 + 0.50 * wallLit, uCalyxDark);
        col = mix(col, calyxBase * cavityDarken + uColorShadow * 0.18, calyxMask * (0.55 + 0.45 * uCalyxDark));

        // Subtle silhouette edge darkening for crisp logo definition on light backgrounds
        float edgeDef = smoothstep(0.0, 0.24, NdotV);
        col = mix(uColorShadow * 0.75 + col * 0.35, col, mix(0.65, 1.0, edgeDef));

        // Gentle filmic highlight rolloff so vivid pinks stay lush without harsh clipping
        col = col / (1.0 + col * 0.18);
        col = clamp(col, 0.0, 1.0);

        gl_FragColor = vec4(col, 1.0);
      }
    `;

    const WIRE_FRAG_SRC = `
      precision mediump float;
      void main() {
        gl_FragColor = vec4(1.0, 0.85, 0.98, 0.38);
      }
    `;

    // =========================================================================
    // 4. Matrix & Color Utilities
    // =========================================================================
    function hexToRgb(hex) {
      const n = parseInt(hex.slice(1), 16);
      return [((n >> 16) & 255) / 255, ((n >> 8) & 255) / 255, (n & 255) / 255];
    }

    function mat4Perspective(fovDeg, aspect, near, far) {
      const f = 1.0 / Math.tan((fovDeg * Math.PI / 180) * 0.5);
      const nf = 1.0 / (near - far);
      return new Float32Array([
        f / aspect, 0, 0, 0,
        0, f, 0, 0,
        0, 0, (far + near) * nf, -1,
        0, 0, 2 * far * near * nf, 0
      ]);
    }

    function mat4Multiply(a, b) {
      const out = new Float32Array(16);
      for (let i = 0; i < 4; i++) {
        for (let j = 0; j < 4; j++) {
          out[j * 4 + i] =
            a[0 * 4 + i] * b[j * 4 + 0] +
            a[1 * 4 + i] * b[j * 4 + 1] +
            a[2 * 4 + i] * b[j * 4 + 2] +
            a[3 * 4 + i] * b[j * 4 + 3];
        }
      }
      return out;
    }

    function mat4RotYX(yaw, pitch) {
      const cy = Math.cos(yaw), sy = Math.sin(yaw);
      const cx = Math.cos(pitch), sx = Math.sin(pitch);
      // Column-major Ry * Rx
      return new Float32Array([
        cy,       0,     -sy,     0,
        sy * sx,  cx,    cy * sx, 0,
        sy * cx,  -sx,   cy * cx, 0,
        0,        0,     0,       1
      ]);
    }

    function mat4TranslateZ(z) {
      return new Float32Array([
        1, 0, 0, 0,
        0, 1, 0, 0,
        0, 0, 1, 0,
        0, 0, z, 1
      ]);
    }

    // =========================================================================
    // 5. WebGL Context Setup (Supports both main stage + optional mini navbar)
    // =========================================================================
    function createRenderer(canvas, hiMesh, wireMesh, state) {
      const gl = canvas.getContext('webgl', {
        antialias: true,
        alpha: true,
        premultipliedAlpha: true,
        preserveDrawingBuffer: false
      });
      if (!gl) return null;

      function compile(type, src) {
        const sh = gl.createShader(type);
        gl.shaderSource(sh, src);
        gl.compileShader(sh);
        if (!gl.getShaderParameter(sh, gl.COMPILE_STATUS)) {
          console.error('Shader error:', gl.getShaderInfoLog(sh));
          return null;
        }
        return sh;
      }

      function link(vsSrc, fsSrc) {
        const prog = gl.createProgram();
        gl.attachShader(prog, compile(gl.VERTEX_SHADER, vsSrc));
        gl.attachShader(prog, compile(gl.FRAGMENT_SHADER, fsSrc));
        gl.linkProgram(prog);
        if (!gl.getProgramParameter(prog, gl.LINK_STATUS)) {
          console.error('Program error:', gl.getProgramInfoLog(prog));
          return null;
        }
        return prog;
      }

      const mainProg = link(VERT_SRC, FRAG_SRC);
      const wireProg = link(VERT_SRC, WIRE_FRAG_SRC);

      // Hi-res star-conforming polar sphere buffers
      const vbo = gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER, vbo);
      gl.bufferData(gl.ARRAY_BUFFER, hiMesh.params, gl.STATIC_DRAW);

      const ibo = gl.createBuffer();
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, ibo);
      gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, hiMesh.indices, gl.STATIC_DRAW);

      // Clean star-aligned quad wireframe buffers
      const wireVbo = gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER, wireVbo);
      gl.bufferData(gl.ARRAY_BUFFER, wireMesh.params, gl.STATIC_DRAW);

      const wireIbo = gl.createBuffer();
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, wireIbo);
      gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, wireMesh.wireIndices, gl.STATIC_DRAW);

      const uniformNames = [
        'uModel', 'uViewProj', 'uCamPos', 'uLightDir', 'uRimDir', 'uWirePush',
        'uShaderMode', 'uKeyIntensity', 'uLightWrap', 'uAmbient', 'uRimIntensity',
        'uStudioArcs', 'uRoughness', 'uSpecIntensity', 'uFresnelBloom', 'uSSS',
        'uBandSteps', 'uBandSoftness', 'uCalyxDark',
        'uColorShadow', 'uColorMid', 'uColorLit', 'uColorHi', 'uColorRim', 'uColorSheen', 'uColorJuice', 'uColorCalyx', 'uCalyxTint',
        'uCalyxSize', 'uCalyxDepth', 'uCalyxBevel', 'uCalyxInner', 'uCalyxLip',
        'uCalyxTwist', 'uOrganic', 'uMicroTex'
      ];
      const loc = {};
      for (const name of uniformNames) loc[name] = gl.getUniformLocation(mainProg, name);

      const wireLoc = {
        uModel: gl.getUniformLocation(wireProg, 'uModel'),
        uViewProj: gl.getUniformLocation(wireProg, 'uViewProj'),
        uWirePush: gl.getUniformLocation(wireProg, 'uWirePush'),
        uCalyxSize: gl.getUniformLocation(wireProg, 'uCalyxSize'),
        uCalyxDepth: gl.getUniformLocation(wireProg, 'uCalyxDepth'),
        uCalyxBevel: gl.getUniformLocation(wireProg, 'uCalyxBevel'),
        uCalyxInner: gl.getUniformLocation(wireProg, 'uCalyxInner'),
        uCalyxLip: gl.getUniformLocation(wireProg, 'uCalyxLip'),
        uCalyxTwist: gl.getUniformLocation(wireProg, 'uCalyxTwist'),
        uOrganic: gl.getUniformLocation(wireProg, 'uOrganic'),
        uMicroTex: gl.getUniformLocation(wireProg, 'uMicroTex')
      };

      const aParamMain = gl.getAttribLocation(mainProg, 'aParam');
      const aParamWire = gl.getAttribLocation(wireProg, 'aParam');

      function draw(allowWireframe) {
        const dpr = Math.min(window.devicePixelRatio || 1, 2);
        const w = Math.max(1, Math.round(canvas.clientWidth * dpr));
        const h = Math.max(1, Math.round(canvas.clientHeight * dpr));
        if (canvas.width !== w || canvas.height !== h) {
          canvas.width = w;
          canvas.height = h;
        }

        gl.viewport(0, 0, w, h);
        gl.clearColor(0, 0, 0, 0);
        gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
        gl.enable(gl.DEPTH_TEST);
        gl.enable(gl.CULL_FACE);
        gl.cullFace(gl.BACK);

        // Compute camera distance from FOV so berry fills ~84% of canvas nicely
        const fovRad = state.fov * Math.PI / 180;
        const camDist = 1.24 / Math.sin(fovRad * 0.5);
        const proj = mat4Perspective(state.fov, w / h, 0.1, 100.0);
        const view = mat4TranslateZ(-camDist);
        const viewProj = mat4Multiply(proj, view);
        const model = mat4RotYX(state.yaw, state.pitch);

        // Key light direction from azimuth & elevation
        const az = state.lightAz * Math.PI / 180;
        const el = state.lightEl * Math.PI / 180;
        const lx = Math.cos(el) * Math.sin(az);
        const ly = Math.sin(el);
        const lz = Math.cos(el) * Math.cos(az);

        // Rim light direction
        const ra = state.rimAngle * Math.PI / 180;
        const rx = Math.sin(ra);
        const ry = -0.35;
        const rz = Math.cos(ra) * 0.45 - 0.35;

        const twistRad = state.calyxTwist * Math.PI / 180;

        gl.useProgram(mainProg);
        gl.bindBuffer(gl.ARRAY_BUFFER, vbo);
        gl.enableVertexAttribArray(aParamMain);
        gl.vertexAttribPointer(aParamMain, 2, gl.FLOAT, false, 0, 0);
        gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, ibo);

        gl.uniformMatrix4fv(loc.uModel, false, model);
        gl.uniformMatrix4fv(loc.uViewProj, false, viewProj);
        gl.uniform3f(loc.uCamPos, 0, 0, camDist);
        gl.uniform3f(loc.uLightDir, lx, ly, lz);
        gl.uniform3f(loc.uRimDir, rx, ry, rz);
        gl.uniform1f(loc.uWirePush, 0.0);

        gl.uniform1i(loc.uShaderMode, state.shaderMode);
        gl.uniform1f(loc.uKeyIntensity, state.keyIntensity);
        gl.uniform1f(loc.uLightWrap, state.lightWrap);
        gl.uniform1f(loc.uAmbient, state.ambient);
        gl.uniform1f(loc.uRimIntensity, state.rimIntensity);
        gl.uniform1f(loc.uStudioArcs, state.studioArcs);
        gl.uniform1f(loc.uRoughness, state.roughness);
        gl.uniform1f(loc.uSpecIntensity, state.specIntensity);
        gl.uniform1f(loc.uFresnelBloom, state.fresnelBloom);
        gl.uniform1f(loc.uSSS, state.sss);
        gl.uniform1f(loc.uBandSteps, state.bandSteps);
        gl.uniform1f(loc.uBandSoftness, state.bandSoftness);
        gl.uniform1f(loc.uCalyxDark, state.calyxDark);

        gl.uniform3fv(loc.uColorShadow, hexToRgb(state.colorShadow));
        gl.uniform3fv(loc.uColorMid, hexToRgb(state.colorMid));
        gl.uniform3fv(loc.uColorLit, hexToRgb(state.colorLit));
        gl.uniform3fv(loc.uColorHi, hexToRgb(state.colorHi));
        gl.uniform3fv(loc.uColorRim, hexToRgb(state.colorRim));
        gl.uniform3fv(loc.uColorSheen, hexToRgb(state.colorSheen || '#f6e4fa'));
        gl.uniform3fv(loc.uColorJuice, hexToRgb(state.colorJuice || state.colorLit));
        gl.uniform3fv(loc.uColorCalyx, hexToRgb(state.colorCalyx || '#2b1f17'));
        gl.uniform1f(loc.uCalyxTint, state.calyxTint || 0);

        gl.uniform1f(loc.uCalyxSize, state.calyxSize);
        gl.uniform1f(loc.uCalyxDepth, state.calyxDepth);
        gl.uniform1f(loc.uCalyxBevel, state.calyxBevel);
        gl.uniform1f(loc.uCalyxInner, state.calyxInner);
        gl.uniform1f(loc.uCalyxLip, state.calyxLip);
        gl.uniform1f(loc.uCalyxTwist, twistRad);
        gl.uniform1f(loc.uOrganic, state.organic);
        gl.uniform1f(loc.uMicroTex, state.microTex);

        gl.drawElements(gl.TRIANGLES, hiMesh.indices.length, gl.UNSIGNED_SHORT, 0);

        // Optional 3D Wireframe Overlay
        if (allowWireframe && state.wireframe) {
          gl.enable(gl.BLEND);
          gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA);
          gl.useProgram(wireProg);
          gl.bindBuffer(gl.ARRAY_BUFFER, wireVbo);
          gl.enableVertexAttribArray(aParamWire);
          gl.vertexAttribPointer(aParamWire, 2, gl.FLOAT, false, 0, 0);
          gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, wireIbo);

          gl.uniformMatrix4fv(wireLoc.uModel, false, model);
          gl.uniformMatrix4fv(wireLoc.uViewProj, false, viewProj);
          gl.uniform1f(wireLoc.uWirePush, 0.004);
          gl.uniform1f(wireLoc.uCalyxSize, state.calyxSize);
          gl.uniform1f(wireLoc.uCalyxDepth, state.calyxDepth);
          gl.uniform1f(wireLoc.uCalyxBevel, state.calyxBevel);
          gl.uniform1f(wireLoc.uCalyxInner, state.calyxInner);
          gl.uniform1f(wireLoc.uCalyxLip, state.calyxLip);
          gl.uniform1f(wireLoc.uCalyxTwist, twistRad);
          gl.uniform1f(wireLoc.uOrganic, state.organic);
          gl.uniform1f(wireLoc.uMicroTex, 0.0);

          gl.drawElements(gl.LINES, wireMesh.wireIndices.length, gl.UNSIGNED_SHORT, 0);
          gl.disable(gl.BLEND);
        }
      }

      return { gl, draw };
    }

  let sharedMeshes = null, sharedLowMeshes = null;
  function meshes(low) {
    if (low) return sharedLowMeshes || (sharedLowMeshes = { hi: buildStarConformingSphere(48, 80), wire: buildStarConformingSphere(20, 32) });
    if (!sharedMeshes) sharedMeshes = { hi: buildStarConformingSphere(96, 160), wire: buildStarConformingSphere(30, 50) };
    return sharedMeshes;
  }

  function mount(canvas, opts) {
    opts = opts || {};
    const reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const state = Object.assign({}, DEFAULT_PRESET, {
      yaw: DEFAULT_POSE.yaw, pitch: DEFAULT_POSE.pitch,
      targetYaw: DEFAULT_POSE.yaw, targetPitch: DEFAULT_POSE.pitch,
      velYaw: 0, velPitch: 0, wireframe: false,
      motion: opts.motion || 'float'
    }, opts.ground === 'dark' ? DARK_GROUND : {}, opts.state || {});
    if (reduce && state.motion !== 'still') state.motion = 'still';
    const home = { yaw: opts.yaw ?? DEFAULT_POSE.yaw, pitch: opts.pitch ?? DEFAULT_POSE.pitch };
    state.yaw = state.targetYaw = home.yaw; state.pitch = state.targetPitch = home.pitch;

    const m = meshes(opts.detail === 'low');
    const renderer = createRenderer(canvas, m.hi, m.wire, state);
    if (!renderer) { canvas.dataset.webgl = 'unavailable'; return null; }

    const minFrame = opts.fps ? 1000 / opts.fps : 0;
    let dragging = false, lastX = 0, lastY = 0, cursorNX = 0, cursorNY = 0, visible = true, raf = 0, lastDraw = 0;
    if (opts.drag !== false) {
      canvas.style.touchAction = 'pan-y';
      canvas.style.cursor = 'grab';
      canvas.addEventListener('pointerdown', (e) => {
        dragging = true; lastX = e.clientX; lastY = e.clientY; state.velYaw = 0; state.velPitch = 0;
        canvas.setPointerCapture(e.pointerId); canvas.style.cursor = 'grabbing';
        wake();
      });
      canvas.addEventListener('pointermove', (e) => {
        if (!dragging) return;
        const dx = e.clientX - lastX, dy = e.clientY - lastY; lastX = e.clientX; lastY = e.clientY;
        const sens = 0.0105;
        state.targetYaw += dx * sens;
        state.targetPitch = Math.max(-1.45, Math.min(1.45, state.targetPitch + dy * sens));
        state.velYaw = dx * sens * 0.45; state.velPitch = dy * sens * 0.45;
        wake();
      });
      const up = () => { if (!dragging) return; dragging = false; canvas.style.cursor = 'grab'; opts.onRelease && opts.onRelease(state); };
      canvas.addEventListener('pointerup', up); canvas.addEventListener('pointercancel', up);
    }
    const area = opts.cursorArea || window;
    area.addEventListener('pointermove', (e) => {
      const w = area === window ? window.innerWidth : area.getBoundingClientRect().width;
      const h = area === window ? window.innerHeight : area.getBoundingClientRect().height;
      const rect = area === window ? { left: 0, top: 0 } : area.getBoundingClientRect();
      cursorNX = ((e.clientX - rect.left) / w) * 2 - 1; cursorNY = ((e.clientY - rect.top) / h) * 2 - 1;
    });

    if ('IntersectionObserver' in window) {
      new IntersectionObserver((en) => {
        visible = en[0].isIntersecting;
        if (visible) wake();
        else if (raf) { cancelAnimationFrame(raf); raf = 0; }
      }).observe(canvas);
    }
    document.addEventListener('visibilitychange', () => { if (!document.hidden) wake(); });

    // opts.persist: a sessionStorage key. The pose and the pointer carry over to the next page, so a navigation
    // (with a cross-document view transition, or a prerendered page) doesn't restart the berry.
    function save() {
      if (!opts.persist) return;
      try {
        sessionStorage.setItem(opts.persist, JSON.stringify({ at: Date.now(), yaw: state.yaw, pitch: state.pitch,
          targetYaw: state.targetYaw, targetPitch: state.targetPitch, velYaw: state.velYaw, cursorNX, cursorNY }));
      } catch (e) { /* storage unavailable */ }
    }
    function restore() {
      if (!opts.persist) return;
      try {
        const s = JSON.parse(sessionStorage.getItem(opts.persist) || 'null');
        if (!s || Date.now() - s.at > 10000) return;
        state.yaw = s.yaw; state.pitch = s.pitch; state.targetYaw = s.targetYaw; state.targetPitch = s.targetPitch;
        state.velYaw = s.velYaw; cursorNX = s.cursorNX; cursorNY = s.cursorNY;
      } catch (e) { /* storage unavailable */ }
    }
    if (opts.persist) {
      restore();
      window.addEventListener('pageswap', save);
      window.addEventListener('pagehide', save);
      // A prerendered page ran this script when it was prerendered: take the pose again when it's shown.
      window.addEventListener('pagereveal', () => { restore(); renderer.draw(false); });
    }
    let lastTime = performance.now();
    function active() {
      return visible && !document.hidden &&
        (dragging || state.ease || state.motion !== 'still' || Math.abs(state.velYaw) > 0.001 || Math.abs(state.velPitch) > 0.001);
    }
    function wake() {
      if (raf || !active()) return;
      lastTime = performance.now();
      raf = requestAnimationFrame(tick);
    }
    function tick(now) {
      raf = 0;
      if (!active()) return;
      if (minFrame && now - lastDraw < minFrame - 4) { raf = requestAnimationFrame(tick); return; }
      lastDraw = now;
      const dt = Math.min(0.05, (now - lastTime) * 0.001); lastTime = now;
      if (!dragging) {
        if (state.motion === 'orbit' || state.motion === 'still') {
          state.targetYaw += state.velYaw;
          state.targetPitch = Math.max(-1.45, Math.min(1.45, state.targetPitch + state.velPitch));
          state.velYaw *= 0.92; state.velPitch *= 0.92;
        } else if (state.motion === 'cursor') {
          state.targetYaw = home.yaw + cursorNX * 0.58;
          state.targetPitch = home.pitch + cursorNY * 0.42;
        } else if (state.motion === 'float') {
          const t = (performance.timeOrigin + now) * 0.001; // the wall clock: the same phase on the next page
          state.targetYaw += state.velYaw; state.velYaw *= 0.94;
          const fy = home.yaw + Math.sin(t * 1.1) * 0.24 + cursorNX * 0.18;
          const fp = home.pitch + Math.cos(t * 0.85) * 0.14 + cursorNY * 0.12;
          state.targetYaw += (fy - state.targetYaw) * 0.04;
          state.targetPitch += (fp - state.targetPitch) * 0.04;
        } else if (state.motion === 'spin') {
          state.targetYaw += dt * 0.95 + state.velYaw; state.velYaw *= 0.94;
          state.targetPitch += (home.pitch - state.targetPitch) * 0.05;
        }
      }
      const lerp = 1.0 - Math.exp(-(state.ease || 12.0) * dt);
      if (state.ease && Math.abs(state.targetYaw - state.yaw) < 0.01) state.ease = 0;
      state.yaw += (state.targetYaw - state.yaw) * lerp;
      state.pitch += (state.targetPitch - state.pitch) * lerp;
      renderer.draw(false);
      if (active()) raf = requestAnimationFrame(tick);
    }
    // Draw the first frame now, so the canvas is never blank on the page's first paint, and animate only when needed.
    renderer.draw(false);
    lastDraw = performance.now();
    if (active()) raf = requestAnimationFrame(tick);

    return {
      state,
      setPose(yaw, pitch, ease, spin) {
        // go the short way round, then add whole turns (spin: +1 or -1) for a flourish
        const twoPi = Math.PI * 2;
        let y = yaw;
        if (spin !== 'exact') { while (y - state.targetYaw > Math.PI) y -= twoPi; while (y - state.targetYaw < -Math.PI) y += twoPi; }
        if (typeof spin === 'number') y += spin * twoPi;
        home.yaw = y; home.pitch = pitch; state.targetYaw = y; state.targetPitch = pitch; state.velYaw = 0; state.velPitch = 0;
        if (ease) { state.ease = ease; wake(); }
        else if (state.motion === 'still') { state.yaw = y; state.pitch = pitch; renderer.draw(false); }
        else { wake(); }
      },
      nudge(dy, dp) { state.velYaw += dy; state.velPitch += (dp || 0); wake(); },
      setMotion(m) { state.motion = reduce ? 'still' : m; wake(); },
      set(patch) { Object.assign(state, patch); renderer.draw(false); wake(); },
      home
    };
  }

  window.AroniaBerry = { mount, DEFAULT_PRESET, DEFAULT_POSE, DARK_GROUND };
})();
