import io
import torch
import random
import tempfile
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from fastapi.responses import Response, FileResponse
from diffusers import AutoPipelineForText2Image, DiffusionPipeline
from diffusers.utils import export_to_video

# Add support for Microsoft DirectML (AMD Graphics Cards)
try:
    import torch_directml
    has_directml = True
except ImportError:
    has_directml = False

app = FastAPI()

# Global pipeline states
image_pipeline = None
video_pipeline = None

class GenerationRequest(BaseModel):
    prompt: str
    negative_prompt: str = ""
    width: int = 512
    height: int = 512
    steps: int = 20
    cfg_scale: float = 7.5
    seed: int = -1

class VideoGenerationRequest(BaseModel):
    prompt: str
    negative_prompt: str = ""
    width: int = 256
    height: int = 256
    num_frames: int = 16
    steps: int = 20
    cfg_scale: float = 7.5
    seed: int = -1

def get_device():
    if torch.cuda.is_available():
        return "cuda"
    elif has_directml:
        return torch_directml.device()
    else:
        return "cpu"

@app.on_event("startup")
async def startup_event():
    global image_pipeline, video_pipeline
    device = get_device()
    
    # We use 32-bit math for CPU to prevent crashing, but 16-bit math for GPUs to save massive amounts of VRAM.
    is_cpu = device == "cpu"
    dtype = torch.float32 if is_cpu else torch.float16
    variant = None if is_cpu else "fp16"

    print(f"Hardware detected: {device}")

    print("Loading SDXL-Turbo Image Model...")
    image_pipeline = AutoPipelineForText2Image.from_pretrained(
        "stabilityai/sdxl-turbo", 
        torch_dtype=dtype,
        safety_checker=None,
        requires_safety_checker=False,
        variant=variant
    )
    image_pipeline.to(device)
    print("Image Model loaded successfully!")

    # ==========================================
    # VIDEO MODEL TOGGLE (Requires 10GB Download)
    # ==========================================
    ENABLE_VIDEO = False # <-- Change this to True when you are ready to use the Video Model!
    
    video_pipeline = None
    if ENABLE_VIDEO:
        print("Loading Text-to-Video Model...")
        video_pipeline = DiffusionPipeline.from_pretrained(
            "damo-vilab/text-to-video-ms-1.7b", 
            torch_dtype=dtype,
            variant=variant
        )
        video_pipeline.to(device)
        print("Video Model loaded successfully!")

    print("All models loaded and ready to generate!")

@app.post("/generate")
async def generate_image(req: GenerationRequest):
    global image_pipeline
    if image_pipeline is None:
        raise HTTPException(status_code=500, detail="Image pipeline not loaded.")

    try:
        seed = req.seed if req.seed != -1 else random.randint(0, 2**32 - 1)
        device = get_device()
        
        # DirectML doesn't support the built in PyTorch generator yet, so we fallback to CPU generator if needed
        gen_device = "cpu" if has_directml else device
        generator = torch.Generator(device=gen_device).manual_seed(seed)

        print(f"Generating Image. Prompt: {req.prompt}")
        image = image_pipeline(
            prompt=req.prompt,
            negative_prompt=req.negative_prompt,
            num_inference_steps=req.steps,
            guidance_scale=req.cfg_scale,
            width=req.width,
            height=req.height,
            generator=generator
        ).images[0]

        img_byte_arr = io.BytesIO()
        image.save(img_byte_arr, format='PNG')
        return Response(content=img_byte_arr.getvalue(), media_type="image/png")

    except Exception as e:
        import traceback
        traceback.print_exc()
        raise HTTPException(status_code=500, detail=str(e))

@app.post("/generate-video")
async def generate_video(req: VideoGenerationRequest):
    global video_pipeline
    if video_pipeline is None:
        raise HTTPException(status_code=500, detail="Video pipeline not loaded.")

    try:
        seed = req.seed if req.seed != -1 else random.randint(0, 2**32 - 1)
        device = get_device()
        
        gen_device = "cpu" if has_directml else device
        generator = torch.Generator(device=gen_device).manual_seed(seed)

        print(f"Generating Video. Prompt: {req.prompt}")
        
        kwargs = {}
        if req.negative_prompt:
            kwargs["negative_prompt"] = req.negative_prompt

        video_frames = video_pipeline(
            prompt=req.prompt,
            num_inference_steps=req.steps,
            num_frames=req.num_frames,
            height=req.height,
            width=req.width,
            guidance_scale=req.cfg_scale,
            generator=generator,
            **kwargs
        ).frames[0]

        temp_file = tempfile.NamedTemporaryFile(delete=False, suffix=".mp4")
        temp_file.close()

        export_to_video(video_frames, temp_file.name, fps=8)
        return FileResponse(temp_file.name, media_type="video/mp4", filename="generated.mp4")

    except Exception as e:
        import traceback
        traceback.print_exc()
        raise HTTPException(status_code=500, detail=str(e))

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="127.0.0.1", port=8000)
