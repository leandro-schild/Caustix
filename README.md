# Caustix

<p align="center">
	<img src="Images/Sponza Render 3.png" alt="Caustix Render" width="100%" />

**Caustix** is a high-performance GPU path tracer built for physically based global illumination, physically based materials, and meant to provide cinematic images and videos. 
\n Caustix utilizes Unity's Compute- and Image Effect Shaders and is written from scratch.

> **Note:** Caustix is currently in active development (WIP) — the latest build may and will occasionally crash

## Features

- Unidirectional Path Tracing
- Disney-inspired principled BSDF:
- Light Tree
- Image-based lighting
- Simple Fog
- Multiple Importance Sampling (partially)
- Spline Camera Path Rendering
- Spatiotemporal Filter

## Goals for the Future
- Fixing Crashes
- Light Tree based MIS
- Adaptive Light Tree Splitting
- Object Instancing
- Bidirectional Path Tracing
- A more sophisticated BTDF
- Generalized Participating Media
- Generalized Subsurface Scattering 
- Fixing Spatiotemporal Filter
- Two-Level BVH
- Making Caustix User-friendly
- Expanding Documentation

## Gallery
<p align="center">
	<img src="Images/Image Sequence_014_0180.png" alt="Caustix Render" width="100%" />
<p align="center">
	<img src="Images/Screenshot 2026-12-05 033050.png" alt="Caustix Render" width="100%" />
<p align="center">
	<img src="Images/Screenshot 2026-09-03 214102.png" alt="Caustix Render" width="100%" />
<p align="center">
	<img src="Images/Screenshot 2026-11-26 004342.png" alt="Caustix Render" width="100%" />
<p align="center">
	<img src="Images/Screenshot 2026-12-07 183446.png" alt="Caustix Render" width="100%" />
<p align="center">
	<img src="Images/Screenshot 2026-11-25 205959.png" alt="Caustix Render" width="100%" />

## References
The **Scenes** presented in the Images can be found here: https://casual-effects.com/data/

**Papers:**
- **Light Tree (ATS):** [Estevez, A., & Kulla, C. (2018)] Importance Sampling of Many Lights with Adaptive Tree Splitting. [PDF](https://fpsunflower.github.io/ckulla/data/many-lights-hpg2018.pdf)
- **Ray-Triangle Intersection:** [Möller, T., & Trumbore, B. (1997)] Fast, Minimum Storage Ray-Triangle Intersection. JGT. 1997. [PDF](https://dl.acm.org/doi/epdf/10.1145/1198555.1198746)
- **Multiple Importance Sampling:** [Veach, E., & Guibas, L. J. (1995)] Optimally Combining Sampling Techniques for Monte Carlo Rendering. [PDF](https://www.cs.jhu.edu/~misha/ReadingSeminar/Papers/Veach95.pdf)
- **Sheen:** [Estevez, A., & Kulla, C. (2017)] Production Friendly Microfacet Sheen BRDF. [PDF](https://aconty.com/pdf/s2017_pbs_imageworks_sheen.pdf)
- **Schlick Approximation:** [Schlick (1994)] An Inexpensive BRDF Model for Physically-Based Rendering* (*Computer Graphics Forum*).
- **Rough Surface Refraction:** [Walter et al. (2007)] Microfacet Models for Refraction through Rough Surfaces (EGSR) [PDF](https://www.cs.cornell.edu/~srm/publications/EGSR07-btdf.pdf)
- **BSDF:** [Burley (2015)] Extending the Disney BRDF to a BSDF with Integrated Subsurface Scattering (SIGGRAPH Course Notes). [PDF](https://blog.selfshadow.com/publications/s2015-shading-course/burley/s2015_pbs_disney_bsdf_notes.pdf)
- **Diffuse BRDF:** [Burley (2015)] Physically-Based Shading at Disney (SIGGRAPH Course Notes). [PDF](https://media.disneyanimation.com/uploads/production/publication_asset/48/asset/s2012_pbs_disney_brdf_notes_v3.pdf)
- **Spatial Filter:** [Dammertz, H., Sewtz, J., Hanika, H., & Lensch, H. P. A. (2010)]: Edge-Avoiding À-Trous Wavelet Transform for fast Global Illumination Filtering (High-Performance Graphics / HPG 2010). [PDF](https://jo.dreggn.org/home/2010_atrous.pdf)


## License
This project is licensed under **MIT license**
