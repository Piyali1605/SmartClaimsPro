from fastapi import FastAPI

app = FastAPI(
    title="Smart Claims API",
    description="API for managing smart claims",
    version="1.0.0"
)

@app.get("/")
def home(): 
    return {
        "message": "Welcome to the Smart Claims API",
        "status": "running"
    }
    
# Get all claims    
@app.get("/claims")    
def get_claims():
    return [
        {
            "id": 1,
            "customer": "John",
            "claim_amount": 1000,
            "status": "Pending"
            
        },
        {
            "id": 2,
            "customer": "David",
            "claim_amount": 2000,
            "status": "Approved"
                    
        },
        {
            "id": 3,
            "customer": "Alice",
            "claim_amount": 1500,
            "status": "Pending"
                     
       }
         
    ]