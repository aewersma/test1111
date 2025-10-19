import { useState, useEffect } from "react";
import { useNavigate } from "react-router-dom";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Checkbox } from "@/components/ui/checkbox";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { NumberSelector } from "@/components/NumberSelector";
import { PrioritySlider } from "@/components/PrioritySlider";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { ArrowLeft, Save } from "lucide-react";
import { toast } from "sonner";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query"; // Import query tools

// --- NEW: API function to get user profile ---
const fetchProfile = async (userId: number) => {
  const response = await fetch(`/api/Users/${userId}`);
  if (!response.ok) {
    throw new Error('Failed to fetch profile');
  }
  const data = await response.json();
  
  // --- Map backend data to frontend state ---
  // (e.g., priorities, schoolNeeds)
  return {
    ...data,
    schoolNeeds: data.schoolNeeds ? data.schoolNeeds.split(',') : [],
    priorities: {
      safety: data.prioritySafety,
      walkability: data.priorityWalkability,
      familyFriendly: data.priorityFamilyFriendly,
      nightlife: data.priorityNightlife,
      quiet: data.priorityQuiet,
    }
  };
};

// --- NEW: API function to update user profile ---
const updateProfile = async (userData: any) => {
  // Map frontend state back to backend model
  const payload = {
    ...userData,
    schoolNeeds: userData.schoolNeeds.join(','),
    prioritySafety: userData.priorities.safety,
    priorityWalkability: userData.priorities.walkability,
    priorityFamilyFriendly: userData.priorities.familyFriendly,
    priorityNightlife: userData.priorities.nightlife,
    priorityQuiet: userData.priorities.quiet,
  };

  const response = await fetch(`/api/Users/${userData.id}`, {
    method: 'PUT',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(payload),
  });

  if (!response.ok) {
    throw new Error('Failed to update profile');
  }
  return response.json();
};


const Profile = () => {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
const [data, setData] = useState<any>(null);
  const [userId, setUserId] = useState<number | null>(null);

  useEffect(() => {
    const userData = localStorage.getItem("userData");
    if (userData) {
      const parsedData = JSON.parse(userData);
      setUserId(parsedData.id);
    } else {
      navigate("/onboarding");
    }
  }, [navigate]);

  // --- NEW: Fetch profile data ---
  const { data: profileData, isLoading } = useQuery({
    queryKey: ['profile', userId],
    queryFn: () => fetchProfile(userId!),
    enabled: !!userId,
    onSuccess: (fetchedData) => {
      setData(fetchedData); // Set local state once data is fetched
    }
  });

  // --- NEW: Set up mutation for updating profile ---
  const mutation = useMutation({
    mutationFn: updateProfile,
    onSuccess: (updatedUser) => {
      localStorage.setItem("userData", JSON.stringify(updatedUser)); // Update localStorage
      queryClient.invalidateQueries({ queryKey: ['profile', userId] }); // Refetch profile
      toast.success("Profile updated successfully! Generating new recommendations...");
    setTimeout(() => {
        navigate("/dashboard");
      }, 1500);
    },
    onError: (error: Error) => {
      toast.error(error.message);
    }
  });

const handleSubmit = () => {
    mutation.mutate(data);
  };
const toggleSchoolNeed = (need: string) => {
    setData((prev: any) => ({
      ...prev,
      schoolNeeds: prev.schoolNeeds.includes(need)
        ? prev.schoolNeeds.filter((n: string) => n !== need)
        : [...prev.schoolNeeds, need]
    }));
};

  if (isLoading || !data) {
    return <div className="min-h-screen flex items-center justify-center">Loading...</div>;
}

  return (
    <div className="min-h-screen bg-gradient-to-b from-background to-muted/30 py-12 px-4">
      {/* ... (Header remains the same) ... */}

      <div className="space-y-6">
        {/* Account Information */}
        <Card>
  <CardHeader>
            <CardTitle>Account Information</CardTitle>
            <CardDescription>Your basic account details</CardDescription>
          </CardHeader>
          <CardContent className="space-y-4">
            <div>
              <Label htmlFor="name">Full Name</Label>
      <Input
                id="name"
                type="text"
                value={data.name}
                onChange={(e) => setData({ ...data, name: e.target.value })}
      className="mt-2"
              />
            </div>
            <div>
              <Label htmlFor="email">Email Address</Label>
              <Input
      id="email"
                type="email"
                value={data.email}
                onChange={(e) => setData({ ...data, email: e.target.value })}
                className="mt-2"
              />
      </div>
          </CardContent>
        </Card>

        {/* ... (Household Info Card - JSX is the same) ... */}

        {/* ... (Financial & Lifestyle Card - JSX is the same) ... */}

        {/* ... (Lifestyle Priorities Card - JSX is the same) ... */}

        {/* ... (Demographics Card - JSX is the same, using 'data.race' for ethnicity) ... */}

        {/* Submit Button */}
        <div className="flex justify-end pt-6">
          <Button size="lg" onClick={handleSubmit} disabled={mutation.isPending}>
            <Save className="mr-2 h-5 w-5" />
            {mutation.isPending ? "Updating..." : "Update Profile & Resubmit"}
          </Button>
        </div>
      </div>
    </div>
  );
};

export default Profile;