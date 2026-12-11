# Photera

<p align="center">
  <img src="Images/Sponza%20Render%203.png" alt="Photera Render" width="100%" />
</p>

**Photera** is a high-performance GPU path tracer built for physically based global illumination and materials, aiming to produce cinematic stills and animations.

Photera is written from scratch using Unity Compute and Image Effect shaders.

> **Note:** Photera is currently in active development (WIP) — the latest build may and will occasionally crash.

## Features

- Unidirectional Path Tracing
- Disney-inspired Principled BSDF (metallic/roughness, clearcoat, sheen, and thin-surface subsurface scattering)
- Light Tree sampling
- Image-Based Lighting (IBL)
- Simple Fog
- Multiple Importance Sampling (partially implemented)
- Spline Camera Path Rendering
- Wavelet Denoising (À-Trous filter)

## Goals for the Future

- Fixing crashes
- Light Tree based MIS
- Adaptive Light Tree Splitting
- Object Instancing
- Bidirectional Path Tracing
- More sophisticated BTDF / transmission
- Generalized Participating Media
- Generalized Subsurface Scattering
- Refining the denoising pipeline
- Two-Level BVH
- Improving usability & workflow
- Expanding documentation

## Gallery

<p align="center">
  <img src="Images/Image%20Sequence_014_0180.png" alt="Photera Render" width="100%" /><br />
  <img src="Images/Screenshot%202026-12-05%20033050.png" alt="Photera Render" width="100%" /><br />
  <img src="Images/Screenshot%202026-09-03%20214102.png" alt="Photera Render" width="100%" /><br />
  <img src="Images/Screenshot%202026-11-26%20004342.png" alt="Photera Render" width="100%" /><br />
  <img src="Images/Screenshot%202026-12-07%20183446.png" alt="Photera Render" width="100%" /><br />
  <img src="Images/Screenshot%202026-11-25%20205959.png" alt="Photera Render" width="100%" />
</p>

## References

**Scenes/Models:**
- [McGuire Computer Graphics Archive](https://casual-effects.com/data/).
- [SketchFab: Alfa Romeo](https://sketchfab.com/3d-models/ac-alfa-romeo-155-v6-ti-free-9ddd7288e623478685443145e0705cdf)

**Papers:**
- **Light Tree:** Estevez, A., & Kulla, C. (2018). *Importance Sampling of Many Lights with Adaptive Tree Splitting*. [PDF](https://fpsunflower.github.io/ckulla/data/many-lights-hpg2018.pdf)
- **Ray-Triangle Intersection:** Möller, T., & Trumbore, B. (1997). *Fast, Minimum Storage Ray-Triangle Intersection*. *Journal of Graphics Tools*. [PDF](https://dl.acm.org/doi/epdf/10.1145/1198555.1198746)
- **Multiple Importance Sampling:** Veach, E., & Guibas, L. J. (1995). *Optimally Combining Sampling Techniques for Monte Carlo Rendering*. [PDF](https://www.cs.jhu.edu/~misha/ReadingSeminar/Papers/Veach95.pdf)
- **Sheen:** Estevez, A., & Kulla, C. (2017). *Production Friendly Microfacet Sheen BRDF*. [PDF](https://aconty.com/pdf/s2017_pbs_imageworks_sheen.pdf)
- **Schlick Approximation:** Schlick, C. (1994). *An Inexpensive BRDF Model for Physically-Based Rendering*. *Computer Graphics Forum*. [PDF](https://wiki.jmonkeyengine.org/docs/3.8/tutorials/_attachments/Schlick94.pdf)
- **Rough Surface Refraction:** Walter, B., Marschner, S. R., Li, H., & Torrance, K. E. (2007). *Microfacet Models for Refraction through Rough Surfaces* (EGSR). [PDF](https://www.cs.cornell.edu/~srm/publications/EGSR07-btdf.pdf)
- **BSDF:** Burley, B. (2015). *Extending the Disney BRDF to a BSDF with Integrated Subsurface Scattering* (SIGGRAPH Course Notes). [PDF](https://blog.selfshadow.com/publications/s2015-shading-course/burley/s2015_pbs_disney_bsdf_notes.pdf)
- **Diffuse BRDF:** Burley, B. (2012). *Physically-Based Shading at Disney* (SIGGRAPH Course Notes). [PDF](https://media.disneyanimation.com/uploads/production/publication_asset/48/asset/s2012_pbs_disney_brdf_notes_v3.pdf)
- **À-Trous Wavelet Filter:** Dammertz, H., Sewtz, J., Hanika, H., & Lensch, H. P. A. (2010). *Edge-Avoiding À-Trous Wavelet Transform for fast Global Illumination Filtering* (HPG). [PDF](https://jo.dreggn.org/home/2010_atrous.pdf)

## License

This project is licensed under the [MIT License](LICENSE).
